using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WebResourcesAsCode.AppCode;

namespace WebResourcesAsCode.Interfaces
{
    internal interface IWebresourceNode
    {
        int DraftImageIndex { get; }
        int SyncedImageIndex { get; }
    }
}