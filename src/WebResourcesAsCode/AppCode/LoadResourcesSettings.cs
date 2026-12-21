using Microsoft.Xrm.Sdk;
using System.Collections.Generic;

namespace WebResourcesAsCode.AppCode
{
    internal class LoadResourcesSettings
    {
        public bool FilterByLcid { get; set; }
        public bool LoadAllWebresources { get; set; }
        public Entity Solution { get; set; }
        public List<int> TypesToload { get; set; } = new List<int>();
    }
}