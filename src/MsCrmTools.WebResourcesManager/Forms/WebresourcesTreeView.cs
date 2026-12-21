using Microsoft.Xrm.Sdk;
using MscrmTools.WebresourcesManager.AppCode;
using MscrmTools.WebresourcesManager.AppCode.Args;
using MscrmTools.WebresourcesManager.AppCode.Exceptions;
using MscrmTools.WebresourcesManager.CustomControls;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using WeifenLuo.WinFormsUI.Docking;
using Label = System.Windows.Forms.Label;
using DirectoryInfo = System.IO.DirectoryInfo;
using XrmTools.UI;

namespace MscrmTools.WebresourcesManager.Forms
{
    public partial class WebresourcesTreeView : DockContent
    {
        private readonly MyPluginControl mainControl;
        private bool lastSearchBarPositionSetting;
        private Entity solution;

        public WebresourcesTreeView()
        {
            InitializeComponent();
            search = new DebouncedAction(this, ApplySearch);
            Disposed += (s, e) => CancelSearch();

            ToolTip tip = new ToolTip(components);
            tip.SetToolTip(chkSearchInContent, "Search also in files content");
            tip.SetToolTip(chkDisplayExpanded, "Display results as expanded");

            SetNotSyncedImageLayout();

            tv.TreeViewNodeSorter = new NodeSorter();
            tv.ShowNodeToolTips = true;
            tv.BeforeExpand += (s, e) =>
            {
                foreach (TreeNode child in e.Node.Nodes)
                    if (child is WebresourceNode resource && pendingMarkers.Remove(resource)) resource.UpdateLinkMarker();
            };

            BuildLegend();
            UI.Guided.Native.WatchTheme(this, RefreshTheme);
            RefreshTheme();
        }

        public void RefreshTheme()
        {
            BackColor = UI.Guided.Look.Page;
            ForeColor = UI.Guided.Look.Ink;
            pnlTop.BackColor = UI.Guided.Look.AccentWash;
            pnlTop.ForeColor = UI.Guided.Look.Ink;
            lblWaitingUpdate.ForeColor = UI.Guided.Look.Ink;
            pnlSolution.BackColor = UI.Guided.Look.Surface;
            lblSolution.ForeColor = UI.Guided.Look.Ink;
            UI.Guided.Native.StyleMenu(tsTvMain);
            UI.Guided.Native.StyleTree(tv);
            UI.Guided.Native.StyleInput(txtSearch);
            chkSearchInContent.ForeColor = UI.Guided.Look.Ink;
            chkDisplayExpanded.ForeColor = UI.Guided.Look.Ink;
            if (pnlLegend != null)
            {
                pnlLegend.BackColor = UI.Guided.Look.Page;
                if (pnlLegend.Controls.Count >= 3)
                {
                    pnlLegend.Controls[0].ForeColor = Theme.RowReady;
                    pnlLegend.Controls[1].ForeColor = Theme.RowConflict;
                    pnlLegend.Controls[2].ForeColor = Theme.Muted;
                }
            }

            RefreshNodeColors(tv.Nodes);
            tv.Invalidate();
        }

        private void RefreshNodeColors(TreeNodeCollection nodes)
        {
            foreach (TreeNode node in nodes)
            {
                if (node is WebresourceNode wn)
                {
                    wn.RefreshColor();
                }
                else if (node is FolderNode fn)
                {
                    RefreshNodeColors(fn.Nodes);
                    fn.SetFolderColor();
                }
            }
        }

        #region Legend

        private Panel pnlLegend;

        /// <summary>Explains the colors and fonts used in the tree</summary>
        private void BuildLegend()
        {
            pnlLegend = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                Padding = new Padding(2, 2, 2, 4),
                BackColor = BackColor
            };
            pnlLegend.Controls.Add(new Label { AutoSize = true, Tag = "keep-fore", Font = Theme.Font, ForeColor = Theme.RowReady, Text = @"Changed, not pushed" });
            pnlLegend.Controls.Add(new Label { AutoSize = true, Tag = "keep-fore", Font = Theme.Font, ForeColor = Theme.RowConflict, Text = @"Unsaved edits" });
            // Italic marks "not linked": the one font outside Theme, kept because the tree uses the same cue
            var italic = new Font(Theme.Font, FontStyle.Italic);
            pnlLegend.Disposed += (s, e) => italic.Dispose();
            pnlLegend.Controls.Add(new Label { AutoSize = true, Tag = "keep-fore", Font = italic, ForeColor = Theme.Muted, Text = @"Not linked to a file" });
            Controls.Add(pnlLegend);
            pnlLegend.SendToBack();
        }

        /// <summary>Shows the colour legend while web resources are listed. The start page is in the document area</summary>
        public void RefreshStartPage()
        {
            if (pnlLegend == null) return;

            pnlLegend.Visible = tv.Nodes.Count > 0;
        }

        /// <summary>
        /// Shows what is open above the tree, for example "Solution: Sales (1.0.0.3)"
        /// </summary>
        public void SetSourceCaption(string caption)
        {
            sourceCaption = caption;
        }

        private string sourceCaption;

        #endregion Legend

        /// <summary>
        /// Updates the linked/unlinked look of every node and restores remembered folder links
        /// </summary>
        public void RefreshLinkMarkers()
        {
            RefreshLinkMarkers(tv.Nodes);
        }

        private void RefreshLinkMarkers(TreeNodeCollection nodes)
        {
            foreach (TreeNode node in nodes)
            {
                (node as WebresourceNode)?.UpdateLinkMarker();

                // Restore the local folder linked to a folder node in a previous session
                if (node is FolderNode folder && string.IsNullOrEmpty(folder.FolderPath))
                {
                    var savedFolderPath = Settings?.GetFolderBinding(folder.ResourceFullPath);
                    if (!string.IsNullOrEmpty(savedFolderPath) && Directory.Exists(savedFolderPath))
                    {
                        folder.FolderPath = savedFolderPath;
                    }
                }

                RefreshLinkMarkers(node.Nodes);
            }
        }

        public WebresourcesTreeView(MyPluginControl mainControl) : this()
        {
            this.mainControl = mainControl;
            mainControl.WebresourcesCache.CollectionChanged += WebresourcesCache_CollectionChanged;
            Disposed += (s, e) => mainControl.WebresourcesCache.CollectionChanged -= WebresourcesCache_CollectionChanged;
        }

        public event EventHandler<NodeSelectedEventArgs> ContextMenuRequested;

        public event EventHandler<ResourceEventArgs> ResourceDisplayRequested;

        public event EventHandler<ResourceEventArgs> ResourceSelected;

        public event EventHandler<InvalidFilesEventArgs> ShowInvalidFilesRequested;

        public event EventHandler ShowPendingUpdatesRequested;

        public List<Webresource> CheckedWebresources
        {
            get
            {
                var nodes = new List<TreeNode>();
                GetCheckedNodes(tv.Nodes, nodes);

                return nodes.Where(n => n is WebresourceNode)
                    .Select(n => ((WebresourceNode)n).Resource)
                    .ToList();
            }
        }

        public int OrganizationMajorVersion { get; set; }

        public IOrganizationService Service { get; set; }

        public Settings Settings { get; set; }

        private void GetCheckedNodes(TreeNodeCollection nodes, List<TreeNode> list)
        {
            foreach (TreeNode aNode in nodes)
            {
                if (aNode.Checked) list.Add(aNode);

                if (aNode.Nodes.Count != 0)
                    GetCheckedNodes(aNode.Nodes, list);
            }
        }

        private void llDismissPendingUpdates_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            var result = MessageBox.Show(this, @"Are you sure you want to dismiss pending updates?

Webresources will be considered has unchanged", @"Question", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.No) return;

            foreach (var webresource in mainControl.WebresourcesCache)
            {
                webresource.ResetState();
            }
        }

        private void llSynchronize_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            ShowPendingUpdatesRequested?.Invoke(this, new EventArgs());
        }

        private void tv_DragDrop(object sender, DragEventArgs e)
        {
            var invalidFilesList = new List<string>();

            // Retrieve the current selected node
            var treeview = (TreeView)sender;
            var location = tv.PointToScreen(Point.Empty);
            var currentNode = treeview.GetNodeAt(e.X - location.X, e.Y - location.Y);

            var files = (string[])e.Data.GetData(DataFormats.FileDrop);

            foreach (var file in files.OrderBy(f => !File.GetAttributes(f).HasFlag(FileAttributes.Directory)).ThenBy(f => Path.GetFileName(f)))
            {
                if (File.GetAttributes(file).HasFlag(FileAttributes.Directory))
                {
                    var di = new DirectoryInfo(file);

                    AddSingleFolder((FolderNode)currentNode, di.Name, di);

                    continue;
                }

                var fi = new FileInfo(file);

                AddFilesAsNodes((FolderNode)currentNode, new List<string> { fi.FullName }, invalidFilesList);

                // Create file if the current node has a filepath in its tag
                // this means, wen resources come from disk
                if (Directory.Exists(((FolderNode)currentNode).FolderPath))
                {
                    var resultingFileName = Path.Combine(((FolderNode)currentNode).FolderPath, fi.Name);
                    if (resultingFileName.ToLower() != fi.FullName.ToLower())
                    {
                        if (DialogResult.Yes == MessageBox.Show(
                                $@"Would you like to also copy this file to folder '{((FolderNode)currentNode).FolderPath}'?",
                                @"Question", MessageBoxButtons.YesNo, MessageBoxIcon.Question))
                        {
                            File.WriteAllBytes(resultingFileName, File.ReadAllBytes(file));
                        }
                    }
                }
            }

            if (invalidFilesList.Any())
            {
                ShowInvalidFilesRequested?.Invoke(this, new InvalidFilesEventArgs(invalidFilesList));
            }

            tv.Sort();
        }

        private void tv_DragOver(object sender, DragEventArgs e)
        {
            // Retrieve the current selected node
            var treeview = (TreeView)sender;
            var treeViewLocation = treeview.PointToScreen(Point.Empty);
            var currentNode = treeview.GetNodeAt(e.X - treeViewLocation.X, e.Y - treeViewLocation.Y);

            if (e.Data.GetDataPresent(DataFormats.FileDrop) && currentNode is FolderNode)
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);

                // File must be an expected file format
                // or a folder
                bool isExtensionValid = files.All(f => Webresource.IsValidExtension(Path.GetExtension(f), Settings) || File.GetAttributes(f).HasFlag(FileAttributes.Directory));

                // Destination node must be a Root or Folder node
                treeview.SelectedNode = currentNode;

                e.Effect = files.Length > 0 && isExtensionValid
                    ? DragDropEffects.All
                    : DragDropEffects.None;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void WebresourcesCache_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                foreach (var resource in e.NewItems.OfType<Webresource>())
                {
                    resource.StateChanged += (s, evt) =>
                    {
                        DisplayWaitingForUpdatePanel();
                    };
                }
            }
        }

        private void WebresourcesTreeView_Enter(object sender, EventArgs e)
        {
            if (lastSearchBarPositionSetting != Settings?.DisplayExplorerSearchBarOnTop)
            {
                lastSearchBarPositionSetting = Settings?.DisplayExplorerSearchBarOnTop ?? false;

                pnlSearch.Dock = Settings?.DisplayExplorerSearchBarOnTop ?? false ? DockStyle.Top : DockStyle.Bottom;

                Invalidate();
            }
        }

        private void WebresourcesTreeView_Load(object sender, EventArgs e)
        {
        }

        #region Treeview Display

        public WebresourceNode AddSingleNode(Webresource resource, string[] nameParts, FolderNode folder = null)
            => AddSingleNode(resource, nameParts, folder, false);

        private WebresourceNode AddSingleNode(Webresource resource, string[] nameParts, FolderNode folder, bool batch)
        {
            var fileName = nameParts.Last();
            WebresourceType type = WebresourceType.Auto;

            if (resource.Type != 0)
            {
                type = (WebresourceType)resource.Type;
            }

            if (type == WebresourceType.Auto)
            {
                if (fileName.IndexOf(".", StringComparison.Ordinal) < 0)
                {
                    if (resource.Type == 0)
                    {
                        return null;
                    }

                    type = (WebresourceType)resource.Type;
                }
                else
                {
                    type = Webresource.GetTypeFromExtension(fileName
                        .Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries).Last());
                }
            }

            WebresourceNode node = null;

            switch (type)
            {
                case WebresourceType.WebPage:
                    node = new WebpageNode(resource, Settings);
                    break;

                case WebresourceType.Css:
                    node = new CssNode(resource, Settings);
                    break;

                case WebresourceType.Data:
                    node = new DataNode(resource, Settings);
                    break;

                case WebresourceType.Gif:
                    node = new GifNode(resource, Settings);
                    break;

                case WebresourceType.Ico:
                    node = new IcoNode(resource, Settings);
                    break;

                case WebresourceType.Jpg:
                    node = new JpgNode(resource, Settings);
                    break;

                case WebresourceType.Png:
                    node = new PngNode(resource, Settings);
                    break;

                case WebresourceType.Resx:
                    node = new ResxNode(resource, Settings);
                    break;

                case WebresourceType.Script:
                    node = new JavaScriptNode(resource, Settings);
                    break;

                case WebresourceType.Silverlight:
                    node = new SilverlightNode(resource, Settings);
                    break;

                case WebresourceType.Vector:
                    node = new VectorNode(resource, Settings);
                    break;

                case WebresourceType.Xsl:
                    node = new XslNode(resource, Settings);
                    break;
            }

            if (node != null && resource.Node != null) node.Checked = resource.Node.Checked;
            if (resource.Node is WebresourceNode previous && previous.Resource == resource) previous.Detach();
            resource.Node = node;

            if (folder != null && node != null)
            {
                node.ForeColor = resource.State == WebresourceState.Saved ? Theme.RowReady :
                  resource.State == WebresourceState.Draft ? Theme.RowConflict : UI.Guided.Look.Ink;

                folder.Nodes.Add(node);

                if (!batch) folder.SetFolderColor();
            }
            if (!batch) node?.UpdateLinkMarker();
            return node;
        }

        public void DisplayNodes(IEnumerable<Webresource> resources, Entity theSolution = null, bool expanded = false)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => DisplayNodes(resources, theSolution, expanded)));
                return;
            }
            CancelSearch();
            solution = theSolution;
            if (solution != null)
            {
                lblSolution.Text =
                    $@"Solution: {solution.GetAttributeValue<string>("friendlyname")} ({solution.GetAttributeValue<string>("version")})";
                pnlSolution.Visible = true;
            }
            else if (!string.IsNullOrEmpty(sourceCaption))
            {
                lblSolution.Text = sourceCaption;
                pnlSolution.Visible = true;
            }
            else
            {
                pnlSolution.Visible = false;
            }

            tv.BeginUpdate();
            try
            {
                tv.Nodes.Clear();
                pendingMarkers.Clear();
                expandedFolders.Clear();
                folders.Clear();
                Populate(mainControl.GetWebresourcesSnapshot(), true);
                if (expanded) tv.ExpandAll();
            }
            finally { tv.EndUpdate(); }
            RefreshStartPage();
            if (txtSearch.TextLength > 0) ScheduleSearch();
        }

        private readonly HashSet<WebresourceNode> pendingMarkers = new HashSet<WebresourceNode>();
        private readonly HashSet<string> expandedFolders = new HashSet<string>();
        private readonly Dictionary<string, FolderNode> folders = new Dictionary<string, FolderNode>(StringComparer.Ordinal);

        private void Populate(IEnumerable<Webresource> resourcesToDisplay, bool reportInvalid)
        {
            var sorter = tv.TreeViewNodeSorter;
            tv.TreeViewNodeSorter = null;
            try { AttachResources(resourcesToDisplay, reportInvalid); }
            finally { tv.TreeViewNodeSorter = sorter; }
            foreach (var path in expandedFolders)
                if (folders.TryGetValue(path, out var folder) && !folder.IsExpanded) folder.Expand();
        }

        private void AttachResources(IEnumerable<Webresource> resourcesToDisplay, bool reportInvalid)
        {
            var rootNodes = new List<TreeNode>();
            var added = new List<Webresource>();

            var invalidFilesList = new List<string>();

            foreach (var resource in resourcesToDisplay)
            {
                if (Webresource.IsNameValid(resource.Name, OrganizationMajorVersion) &&
                    Webresource.IsValidExtension(Path.GetExtension(resource.Name), Settings))
                {
                    added.Add(resource);
                    var nameParts = resource.Name.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);

                    if (nameParts.Length == 1)
                    {
                        var node = RestoreNode(resource, nameParts, null, reportInvalid);
                        if (node != null)
                        {
                            rootNodes.Add(node);
                        }
                    }
                    else
                    {
                        AddFolderNode(resource, nameParts, rootNodes, reportInvalid);
                    }
                }
                else
                {
                    invalidFilesList.Add(resource.Name);
                }
            }

            if (reportInvalid && invalidFilesList.Any())
            {
                ShowInvalidFilesRequested?.Invoke(this, new InvalidFilesEventArgs(invalidFilesList));
            }

            tv.Nodes.AddRange(rootNodes.ToArray());
            // Recompute each folder once, after all its children have been attached.
            foreach (var folder in folders.Values.OrderByDescending(f => f.ResourceFullPath.Length))
                folder.SetFolderColor(false);
            foreach (var resource in added)
            {
                if (!(resource.Node is WebresourceNode node)) continue;
                if (node.Parent == null || node.Parent.IsExpanded) node.UpdateLinkMarker();
                else pendingMarkers.Add(node);
            }
        }

        internal void AddFilesAsNodes(FolderNode parentNode, List<string> files, List<string> invalidFileNames)
        {
            foreach (string fileName in files)
            {
                var fi = new FileInfo(fileName);
                var ext = fi.Extension;
                if (ext.Length > 0)
                {
                    ext = ext.Remove(0, 1);
                }

                //Test valid characters
                if (Webresource.IsNameValid(fi.Name, OrganizationMajorVersion) && Webresource.IsValidExtension(ext, Settings))
                {
                    var name = $"{parentNode.ResourceFullPath}/{fi.Name}";

                    var resource = new Webresource(name, fi.FullName, WebresourceType.Auto, mainControl, Settings);
                    if (mainControl.WebresourcesCache.All(w => w.Name != resource.Name))
                    {
                        mainControl.WebresourcesCache.Add(resource);
                    }

                    AddSingleNode(resource, resource.Name.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries),
                        parentNode);
                    parentNode.Expand();
                }
                else
                {
                    invalidFileNames?.Add(fileName);
                }
            }

            tv.Sort();
            RefreshLinkMarkers(parentNode.Nodes);
        }

        internal void AddNewWebresource(FolderNode parentNode, WebresourceType type)
        {
            var map = WebresourceMapper.Instance.Items.First(i => i.Type == type);

            using (var nwrDialog = new NewWebResourceDialog(map.Extension, OrganizationMajorVersion))
            {
                if (nwrDialog.ShowDialog(mainControl) == DialogResult.OK)
                {
                    var name = $"{parentNode.ResourceFullPath}/{nwrDialog.WebresourceName}";

                    var resource = new Webresource(name, null, type, mainControl, Settings);
                    if (mainControl.WebresourcesCache.All(w => w.Name != resource.Name))
                    {
                        mainControl.WebresourcesCache.Add(resource);
                    }

                    AddSingleNode(resource, name.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries), parentNode);

                    parentNode.Expand();
                }
            }
        }

        internal void AddSingleFolder(FolderNode node, string folderName, DirectoryInfo di = null, List<string> invalidFileNames = null)
        {
            var folderNode = new FolderNode(false, $"{node.ResourceFullPath}/{folderName}", di?.FullName);
            node.Nodes.Add(folderNode);

            if (di != null && Directory.Exists(di.FullName))
            {
                foreach (var subdirectory in di.GetDirectories())
                {
                    AddSingleFolder(folderNode, subdirectory.Name, subdirectory, invalidFileNames);
                }

                AddFilesAsNodes(folderNode, di.GetFiles().Select(f => f.FullName).ToList(), invalidFileNames);
            }
        }

        internal void DuplicateWebresource(WebresourceNode node)
        {
            var selectedResource = node.Resource;
            var map = WebresourceMapper.Instance.Items.First(i => (int)i.Type == selectedResource.Type);

            using (var nwrDialog = new NewWebResourceDialog(map.Extension, OrganizationMajorVersion))
            {
                if (nwrDialog.ShowDialog(mainControl) == DialogResult.OK)
                {
                    var name = $"{((FolderNode)node.Parent).ResourceFullPath}/{nwrDialog.WebresourceName}";

                    var resource = selectedResource.Clone(name);
                    if (mainControl.WebresourcesCache.All(w => w.Name != resource.Name))
                    {
                        mainControl.WebresourcesCache.Add(resource);
                    }

                    AddSingleNode(resource, name.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries), (FolderNode)node.Parent);

                    node.Parent.Expand();
                }
            }
        }

        internal void RefreshFolderNodeContent(FolderNode folderNode, List<string> invalidFilenames, List<string> extensionsToLoad)
        {
            var path = folderNode.FolderPath;
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return;

            var di = new DirectoryInfo(path);
            var subNodes = folderNode.Nodes;
            var subFolders = di.GetDirectories();

            foreach (var subFolder in subFolders)
            {
                if (!subNodes.ContainsKey(subFolder.Name) || !(subNodes[subFolder.Name] is FolderNode fn))
                {
                    var newFolderNode = new FolderNode(false, subFolder.FullName, subFolder.FullName);
                    folderNode.Nodes.Add(newFolderNode);

                    RefreshFolderNodeContent(newFolderNode, invalidFilenames, extensionsToLoad);
                }
                else
                {
                    fn.FolderPath = subFolder.FullName;
                    RefreshFolderNodeContent(fn, invalidFilenames, extensionsToLoad);
                }
            }

            foreach (FileInfo fiChild in di.GetFiles("*.*", SearchOption.TopDirectoryOnly))
            {
                if (Webresource.IsNameValid(fiChild.Name, OrganizationMajorVersion) && Webresource.IsValidExtension(fiChild.Extension, Settings))
                {
                    if (extensionsToLoad == null || extensionsToLoad.Contains(fiChild.Extension))
                    {
                        if (!subNodes.ContainsKey(fiChild.Name) || !(subNodes[fiChild.Name] is WebresourceNode wn))
                        {
                            try
                            {
                                var name = $"{folderNode.FullPath.Replace("\\", "/")}/{fiChild.Name}";

                                var resource = new Webresource(name, fiChild.FullName, WebresourceType.Auto,
                                    mainControl, Settings);
                                AddSingleNode(resource,
                                    resource.Name.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries),
                                    folderNode);
                            }
                            catch (UnknownExtensionException)
                            {
                                invalidFilenames.Add(fiChild.FullName);
                            }
                        }
                        else
                        {
                            wn.Resource.ReplaceContent(Convert.ToBase64String(File.ReadAllBytes(fiChild.FullName)), fiChild.FullName);
                        }
                    }
                }
                else if (!Webresource.IsNameValid(fiChild.Name, OrganizationMajorVersion) || !Webresource.SkipErrorForInvalidExtension(fiChild.Extension, Settings))
                {
                    invalidFilenames.Add(fiChild.FullName);
                }
            }
        }

        private WebresourceNode RestoreNode(Webresource resource, string[] parts, FolderNode folder, bool reload)
        {
            if (reload || !(resource.Node is WebresourceNode node) || node.Resource != resource)
                return AddSingleNode(resource, parts, folder, true);
            node.RefreshColor();
            if (folder != null)
            {
                folder.Nodes.Add(node);
            }
            return node;
        }

        private void AddFolderNode(Webresource resource, string[] nameParts, List<TreeNode> roots, bool reload)
        {
            FolderNode parentFolder = null;
            var path = string.Empty;
            for (int i = 0; i < nameParts.Length - 1; i++)
            {
                path = i == 0 ? nameParts[i] : path + "/" + nameParts[i];
                if (!folders.TryGetValue(path, out var folder))
                {
                    folder = new FolderNode(i == 0, path);
                    var saved = Settings?.GetFolderBinding(path);
                    if (!string.IsNullOrEmpty(saved) && Directory.Exists(saved)) folder.FolderPath = saved;
                    if (parentFolder == null) roots.Add(folder);
                    else parentFolder.Nodes.Add(folder);
                    folders.Add(path, folder);
                }
                parentFolder = folder;
            }
            RestoreNode(resource, nameParts, parentFolder, reload);
        }

        #endregion Treeview Display

        #region Search bar

        private readonly DebouncedAction search;
        private CancellationTokenSource pendingSearch;

        private void CancelSearch()
        {
            pendingSearch?.Cancel();
            search?.Cancel();
        }

        private void ScheduleSearch()
        {
            CancelSearch();
            txtSearch.BackColor = UI.Guided.Look.Surface;
            search?.Schedule(txtSearch.TextLength == 0, chkSearchInContent.Checked ? 300 : 200);
        }

        private async void ApplySearch()
        {
            if (mainControl == null || IsDisposed || Disposing) return;
            var query = txtSearch.Text;
            var content = chkSearchInContent.Checked && query.Length != 0;
            using (var request = new CancellationTokenSource())
            {
                pendingSearch = request;
                try
                {
                    var token = request.Token;
                    var snapshot = mainControl.GetWebresourcesSnapshot().Select(resource => new
                    {
                        Resource = resource,
                        Name = resource.ToString(),
                        Content = content ? resource.UpdatedStringContent : null
                    }).ToArray();
                    var matches = query.Length == 0 ? snapshot.Select(x => x.Resource).ToArray()
                        : await System.Threading.Tasks.Task.Run(() => snapshot.Where(x =>
                        {
                            token.ThrowIfCancellationRequested();
                            return x.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                                || (x.Content?.IndexOf(query, StringComparison.OrdinalIgnoreCase) ?? -1) >= 0;
                        }).Select(x => x.Resource).ToArray(), token);
                    if (token.IsCancellationRequested || IsDisposed || Disposing) return;
                    if (!mainControl.GetWebresourcesSnapshot().SequenceEqual(snapshot.Select(x => x.Resource)))
                    {
                        ScheduleSearch();
                        return;
                    }

                    txtSearch.BackColor = matches.Length == 0 && query.Length > 0 ? Color.LightCoral : UI.Guided.Look.Surface;
                    var wanted = new HashSet<Webresource>(matches);
                    var top = tv.TopNode;
                    var selection = tv.SelectedNode;
                    tv.BeginUpdate();
                    try
                    {
                        folders.Clear();
                        RetainMatches(tv.Nodes, wanted);
                        if (wanted.Count > 0) Populate(wanted, false);
                        if (chkDisplayExpanded.Checked && wanted.Count > 0) tv.ExpandAll();
                        if (selection?.TreeView == tv && tv.SelectedNode != selection) tv.SelectedNode = selection;
                        if (top?.TreeView == tv) tv.TopNode = top;
                    }
                    finally { tv.EndUpdate(); }
                    RefreshStartPage();
                }
                catch (OperationCanceledException) when (request.IsCancellationRequested) { }
                catch (Exception error)
                {
                    if (!request.IsCancellationRequested && !IsDisposed && !Disposing)
                        MessageBox.Show(this, error.Message, "Search web resources", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (pendingSearch == request) pendingSearch = null;
                }
            }
        }

        private void RetainMatches(TreeNodeCollection nodes, HashSet<Webresource> wanted)
        {
            for (var i = nodes.Count - 1; i >= 0; i--)
            {
                if (nodes[i] is FolderNode folder)
                {
                    if (folder.IsExpanded) expandedFolders.Add(folder.ResourceFullPath);
                    else expandedFolders.Remove(folder.ResourceFullPath);
                    RetainMatches(folder.Nodes, wanted);
                    if (folder.Nodes.Count == 0) folder.Remove();
                    else
                    {
                        folder.SetFolderColor(false);
                        folders[folder.ResourceFullPath] = folder;
                    }
                }
                else if (nodes[i] is WebresourceNode file && !wanted.Remove(file.Resource))
                {
                    pendingMarkers.Remove(file);
                    file.Remove();
                }
            }
        }

        private void chkDisplayExpanded_CheckedChanged(object sender, EventArgs e)
        {
            if (chkDisplayExpanded.Checked)
            {
                tsbExpandAll_Click(tsbExpandAll, new EventArgs());
            }
            else
            {
                tsbCollapseAll_Click(tsbCollapseAll, new EventArgs());
            }
        }

        private void chkSearchInContent_CheckedChanged(object sender, EventArgs e)
        {
            ScheduleSearch();
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            ScheduleSearch();
        }

        #endregion Search bar

        #region Menu events

        private void tsbCheckAll_Click(object sender, EventArgs e)
        {
            foreach (TreeNode node in tv.Nodes)
                node.Checked = true;
        }

        private void tsbClearAll_Click(object sender, EventArgs e)
        {
            foreach (TreeNode node in tv.Nodes)
                node.Checked = false;
        }

        private void tsbCollapseAll_Click(object sender, EventArgs e)
        {
            expandedFolders.Clear();
            tv.CollapseAll();
        }

        private void tsbExpandAll_Click(object sender, EventArgs e)
        {
            tv.ExpandAll();
        }

        private void tsbNewRoot_Click(object sender, EventArgs e)
        {
            using (var nrd = new NewRootDialog { StartPosition = FormStartPosition.CenterParent })
            {
                if (nrd.ShowDialog(ParentForm) == DialogResult.OK)
                {
                    var rootNode = new FolderNode(true, nrd.RootName);

                    tv.Nodes.Add(rootNode);

                    tv.TreeViewNodeSorter = new NodeSorter();
                    tv.Sort();
                    RefreshStartPage();
                }
            }
        }

        #endregion Menu events

        #region Treeview events

        private bool checkingFolder;

        private void tv_AfterCheck(object sender, TreeViewEventArgs e)
        {
            if (checkingFolder || !(e.Node is FolderNode folder)) return;
            checkingFolder = true;
            tv.BeginUpdate();
            try { folder.SetChildsCheckState(); }
            finally
            {
                tv.EndUpdate();
                checkingFolder = false;
            }
        }

        private void tv_AfterSelect(object sender, TreeViewEventArgs e)
        {
            tv.SelectedNode = e.Node;
            ResourceSelected?.Invoke(this, new ResourceEventArgs((e.Node as WebresourceNode)?.Resource));

            ResourceDisplayRequested?.Invoke(this, new ResourceEventArgs((e.Node as WebresourceNode)?.Resource));
        }

        private void tv_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                ContextMenuRequested?.Invoke(this, new NodeSelectedEventArgs(e.Node, new Point(e.Location.X, e.Location.Y + pnlSolution.Height + (Settings.DisplayExplorerSearchBarOnTop ? pnlSearch.Height : 0))));
            }
        }

        #endregion Treeview events

        #region Other methods

        public void DisplayWaitingForUpdatePanel()
        {
            // Changes waiting to be pushed are counted on the toolbar's Push changes button,
            // which also lets them be marked as unchanged: the explorer banner is not used anymore
            if (pnlTop.Visible)
            {
                Invoke(new Action(() => pnlTop.Visible = false));
            }
        }

        private void SetNotSyncedImageLayout()
        {
            for (var i = 0; i < 14; i++)
            {
                var image = (Image)ilWebResourceTypes.Images[i].Clone();
                Bitmap bmp = new Bitmap(image.Width, image.Height);

                using (Graphics gfx = Graphics.FromImage(bmp))
                {
                    //create a color matrix object
                    ColorMatrix matrix = new ColorMatrix();

                    //set the opacity
                    matrix.Matrix33 = 0.5f;

                    //create image attributes
                    ImageAttributes attributes = new ImageAttributes();

                    //set the color(opacity) of the image
                    attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);

                    //now draw the image
                    gfx.DrawImage(image, new Rectangle(0, 0, 16, 16), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel,
                        attributes);
                }

                ilWebResourceTypes.Images[i + 14] = bmp;
            }
        }

        #endregion Other methods
    }

    /// <summary>
    /// Links of the start page
    /// </summary>
    public enum StartAction
    {
        OpenSolution,
        OpenAll,
        OpenFolder,
        OpenRecent,
        Help
    }

    public class StartActionEventArgs : EventArgs
    {
        public StartActionEventArgs(StartAction action, RecentSolution solution)
        {
            Action = action;
            Solution = solution;
        }

        public StartAction Action { get; }

        public RecentSolution Solution { get; }
    }
}
