using System.Collections.Generic;

namespace WebResourcesAsCode.AppCode
{
    internal class UpdateResourcesResult
    {
        public IEnumerable<Webresource> FaultedResources { get; internal set; }
        public bool Publish { get; internal set; }
        public bool AddToSolution { get; internal set; }
        public string SolutionUniqueName { get; set; }
    }
}