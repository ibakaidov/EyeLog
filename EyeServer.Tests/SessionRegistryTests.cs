using System;
using System.Collections.Generic;
using System.Linq;
using EyeServer.Models;
using EyeServer.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EyeServer.Tests
{
    [TestClass]
    public sealed class SessionRegistryTests
    {
        [TestMethod]
        public void CreateSession_ReturnsActiveSession()
        {
            var clock = new FakeSessionClock(DateTimeOffset.UtcNow);
            var registry = CreateRegistry(clock);

            var result = registry.Create(CreateRequest("app-1"));

            Assert.AreNotEqual(Guid.Empty, result.SessionId);
            Assert.IsTrue(registry.IsActive(result.SessionId));
        }

        [TestMethod]
        public void CreateSession_ReplacesExistingAppSession()
        {
            var clock = new FakeSessionClock(DateTimeOffset.UtcNow);
            var registry = CreateRegistry(clock);

            var first = registry.Create(CreateRequest("app-1"));
            clock.Advance(TimeSpan.FromSeconds(1));
            var second = registry.Create(CreateRequest("app-1"));

            Assert.AreNotEqual(first.SessionId, second.SessionId);
            Assert.IsFalse(registry.IsActive(first.SessionId));
            Assert.IsTrue(registry.IsActive(second.SessionId));
        }

        [TestMethod]
        public void ExpireStale_RemovesExpiredSessions()
        {
            var start = DateTimeOffset.UtcNow;
            var clock = new FakeSessionClock(start);
            var registry = CreateRegistry(clock);

            var result = registry.Create(CreateRequest("app-1"));
            clock.Advance(TimeSpan.FromMinutes(2).Add(TimeSpan.FromMilliseconds(1)));

            var expired = registry.ExpireStale();

            CollectionAssert.Contains(expired.ToList(), result.SessionId);
            Assert.IsFalse(registry.IsActive(result.SessionId));
        }

        [TestMethod]
        public void ProcessGaze_UsesSessionIdForUpdates()
        {
            var clock = new FakeSessionClock(DateTimeOffset.UtcNow);
            var registry = CreateRegistry(clock);

            var result = registry.Create(CreateRequest("app-1"));
            var gaze = new GazePointDto { X = 50, Y = 50, Timestamp = 0 };

            var updates = registry.ProcessGaze(gaze).ToList();

            Assert.AreEqual(1, updates.Count);
            Assert.AreEqual("enter", updates[0].Event);
            Assert.AreEqual(result.SessionId, updates[0].Uuid);
        }

        private static SessionRegistry CreateRegistry(ISessionClock clock)
        {
            var options = new SessionOptions(TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(1));
            return new SessionRegistry(options, clock);
        }

        private static SessionCreateRequest CreateRequest(string appId)
        {
            return new SessionCreateRequest
            {
                AppId = appId,
                Bounds = new List<BoundDto>
                {
                    new BoundDto { X = 0, Y = 0, Width = 100, Height = 100 }
                },
                ClickTimeoutMs = 1000,
                ExitTimeoutMs = 50
            };
        }

        private sealed class FakeSessionClock : ISessionClock
        {
            private DateTimeOffset _now;

            public FakeSessionClock(DateTimeOffset now)
            {
                _now = now;
            }

            public DateTimeOffset UtcNow => _now;

            public void Advance(TimeSpan delta)
            {
                _now = _now.Add(delta);
            }
        }
    }
}
