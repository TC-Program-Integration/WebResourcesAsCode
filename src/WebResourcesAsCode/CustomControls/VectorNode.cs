using WebResourcesAsCode.AppCode;

namespace WebResourcesAsCode.CustomControls
{
    internal class VectorNode : WebresourceNode
    {
        private const int DraftImageIndex = 26;
        private const int SyncedImageIndex = 12;

        public VectorNode(Webresource resource, Settings settings) : base(resource, DraftImageIndex, SyncedImageIndex, settings)
        {
        }
    }
}