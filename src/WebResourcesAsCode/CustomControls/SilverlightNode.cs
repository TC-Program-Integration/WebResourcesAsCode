using WebResourcesAsCode.AppCode;

namespace WebResourcesAsCode.CustomControls
{
    internal class SilverlightNode : WebresourceNode
    {
        private const int DraftImageIndex = 23;
        private const int SyncedImageIndex = 9;

        public SilverlightNode(Webresource resource, Settings settings) : base(resource, DraftImageIndex, SyncedImageIndex, settings)
        {
        }
    }
}