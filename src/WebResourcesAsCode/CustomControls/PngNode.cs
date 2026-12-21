using WebResourcesAsCode.AppCode;

namespace WebResourcesAsCode.CustomControls
{
    internal class PngNode : WebresourceNode
    {
        private const int DraftImageIndex = 20;
        private const int SyncedImageIndex = 6;

        public PngNode(Webresource resource, Settings settings) : base(resource, DraftImageIndex, SyncedImageIndex, settings)
        {
        }
    }
}