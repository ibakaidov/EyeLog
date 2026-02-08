using System;
using System.IO;
using System.Net.Sockets;

namespace EyeServer.Hosting
{
    public static class PortGuard
    {
        public static bool IsAddressInUse(Exception exception)
        {
            var current = exception;
            while (current != null)
            {
                if (current is SocketException socketException &&
                    socketException.SocketErrorCode == SocketError.AddressAlreadyInUse)
                {
                    return true;
                }

                if (current is IOException ioException &&
                    ioException.InnerException is SocketException innerSocket &&
                    innerSocket.SocketErrorCode == SocketError.AddressAlreadyInUse)
                {
                    return true;
                }

                current = current.InnerException;
            }

            return false;
        }
    }
}
