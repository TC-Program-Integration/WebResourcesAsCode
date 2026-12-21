using System;

namespace WebResourcesAsCode.AppCode.Exceptions
{
    internal class UnknownExtensionException : Exception
    {
        public UnknownExtensionException(string message) : base(message)
        {
        }
    }
}