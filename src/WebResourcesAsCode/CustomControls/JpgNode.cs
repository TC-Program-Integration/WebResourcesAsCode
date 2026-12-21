using WebResourcesAsCode.AppCode;

namespace WebResourcesAsCode.CustomControls
{
    internal class JpgNode : WebresourceNode
    {
        private const int DraftImageIndex = 20;
        private const int SyncedImageIndex = 6;

        public JpgNode(Webresource resource, Settings settings) : base(resource, DraftImageIndex, SyncedImageIndex, settings)
        {
        }
    }
}