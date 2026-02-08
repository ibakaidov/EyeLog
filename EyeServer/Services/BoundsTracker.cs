using System;
using System.Collections.Generic;
using EyeServer.Core;
using EyeServer.Models;

namespace EyeServer.Services
{
    public sealed class BoundsTracker
    {
        private readonly Bound[] _bounds;
        private readonly long _clickTimeoutMs;
        private readonly long _exitTimeoutMs;

        private long _lastExitStartMs = -1;
        private long _lastEnterMs;
        private int _lastSelected = -1;
        private long _lastClicksCount;

        public BoundsTracker(Bound[] bounds, long clickTimeoutMs, long exitTimeoutMs)
        {
            _bounds = bounds ?? Array.Empty<Bound>();
            _clickTimeoutMs = clickTimeoutMs <= 0 ? 1000 : clickTimeoutMs;
            _exitTimeoutMs = exitTimeoutMs <= 0 ? 50 : exitTimeoutMs;
        }

        public IEnumerable<TrackUpdateDto> ProcessGaze(GazePointDto gaze)
        {
            if (_bounds.Length == 0)
            {
                yield break;
            }

            var nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var nowInside = -1;
            for (var i = 0; i < _bounds.Length; i++)
            {
                if (_bounds[i].Contains((int)gaze.X, (int)gaze.Y))
                {
                    nowInside = i;
                }
            }

            var isEnter = _lastSelected == -1 && nowInside != -1;
            var isExit = _lastSelected != -1 && nowInside != _lastSelected;
            var isStay = _lastSelected != -1 && nowInside == _lastSelected;

            if (isEnter)
            {
                _lastEnterMs = nowMs;
                _lastSelected = nowInside;
                _lastClicksCount = 0;
                _lastExitStartMs = -1;

                yield return new TrackUpdateDto
                {
                    Event = "enter",
                    Index = nowInside,
                    Timestamp = nowMs
                };
            }

            if (isExit)
            {
                var exitUpdate = HandleExit(nowMs);
                if (exitUpdate != null)
                {
                    yield return exitUpdate;
                }
            }

            if (isStay)
            {
                _lastExitStartMs = -1;
                var clickUpdate = HandleStay(nowMs);
                if (clickUpdate != null)
                {
                    yield return clickUpdate;
                }
            }
        }

        private TrackUpdateDto HandleExit(long nowMs)
        {
            if (_lastExitStartMs == -1)
            {
                _lastExitStartMs = nowMs;
                return null;
            }

            if (nowMs - _lastExitStartMs <= _exitTimeoutMs)
            {
                return null;
            }

            var previousIndex = _lastSelected;
            _lastSelected = -1;
            _lastExitStartMs = -1;

            return new TrackUpdateDto
            {
                Event = "exit",
                Index = previousIndex,
                Timestamp = nowMs
            };
        }

        private TrackUpdateDto HandleStay(long nowMs)
        {
            var insideTime = nowMs - _lastEnterMs;
            var clicks = insideTime / _clickTimeoutMs;

            if (clicks == _lastClicksCount)
            {
                return null;
            }

            _lastClicksCount = clicks;
            if (clicks <= 0)
            {
                return null;
            }

            return new TrackUpdateDto
            {
                Event = "click",
                Index = _lastSelected,
                Clicks = clicks,
                Timestamp = nowMs
            };
        }
    }
}
