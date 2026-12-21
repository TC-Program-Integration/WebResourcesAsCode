using Microsoft.Xrm.Sdk;
using System.Collections.Generic;

namespace WebResourcesAsCode.AppCode.Script
{
    internal interface IUiUtem
    {
        Entity Item { get; }
        List<string> Libraries { get; }

        List<CdsFormControl> GetControls(int userLcid);
    }
}