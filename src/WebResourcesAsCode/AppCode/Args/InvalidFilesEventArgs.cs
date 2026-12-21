using System;
using System.Collections.Generic;

namespace WebResourcesAsCode.AppCode.Args
{
    public class InvalidFilesEventArgs : EventArgs
    {
        public InvalidFilesEventArgs(List<string> invalidFilesList)
        {
            InvalidFilesList = invalidFilesList;
        }

        public List<string> InvalidFilesList { get; }
    }
}