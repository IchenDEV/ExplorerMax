using Explorer.EXUI;
using Explorer.Helper;
using Microsoft.Toolkit.Uwp;
using Microsoft.Toolkit.Uwp.Helpers;
using Microsoft.Toolkit.Uwp.UI.Controls;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Windows.ApplicationModel.Core;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.Resources;
using Windows.ApplicationModel.UserActivities;
using Windows.Services.Store;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Search;
using Windows.Storage.Streams;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.Popups;
using Windows.UI.StartScreen;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace Explorer
{
    public enum ViewMode
    {
        GVSingle, GVLarge, GVSmall, DV, GVDrvice
    }
    public sealed partial class Main : UserControl, INotifyPropertyChanged
    {
        #region 用于数据绑定更新
        public event PropertyChangedEventHandler PropertyChanged = delegate { };

        public void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            this.PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion

        public delegate void PathChangedHandler(StorageItem path);
        public event PathChangedHandler PathChanged;

        UserActivitySession _currentActivity;
        //用户记录
        private async Task GenerateActivityAsync(string name, string Uri, string path)
        {
            // Get the default UserActivityChannel and query it for our UserActivity. If the activity doesn't exist, one is created.
            UserActivityChannel channel = UserActivityChannel.GetDefault();
            UserActivity userActivity = await channel.GetOrCreateUserActivityAsync("main");

            // Populate required properties
            userActivity.VisualElements.DisplayText = name;
            userActivity.ActivationUri = new Uri(Uri);

            userActivity.VisualElements.Description = path;

            //Save
            await userActivity.SaveAsync(); //save the new metadata

            // Dispose of any current UserActivitySession, and create a new one.
            _currentActivity?.Dispose();
            _currentActivity = userActivity.CreateSession();
        }

        SearchIndex index = new SearchIndex();

        bool isLoaed = false;
        //DG或GV的选中项
        StorageItem SelectedItem = new StorageItem();
        private readonly List<StorageItem> SelectedItems = new List<StorageItem>();
        Data Data = new Data();
        //前进后退栈
        ObservableCollection<StorageItem> ViewStack = new ObservableCollection<StorageItem>();
        ObservableCollection<StorageItem> ViewStackNext = new ObservableCollection<StorageItem>();

        //当前视图
        //ObservableCollection<StorageItem> currentView = new ObservableCollection<StorageItem>();


        IncrementalLoadingCollection<StorageItemSource, StorageItem> currentView;

        public Main(string path)
        {
            this.InitializeComponent();
            //初始化其他
            Initialize();
            OnStartNav();
            OnStartNav(path);
        }


        public Main()
        {
            this.InitializeComponent();

            //初始化其他
            Initialize();
            OnStartNav();
        }

        /// <summary>
        /// 初始化
        /// </summary>
        private void Initialize()
        {
            //监测剪贴板变化
            Clipboard.ContentChanged += Clipboard_ContentChanged;
            //监测视图的变化
            Data.currentViewData.CollectionChanged += CurrentView_CollectionChanged;
            //检测前进后退栈的变化
            ViewStack.CollectionChanged += ViewStack_CollectionChanged;
            ViewStackNext.CollectionChanged += ViewStackNext_CollectionChanged;
            if (Microsoft.Services.Store.Engagement.StoreServicesFeedbackLauncher.IsSupported())
            {
                //    this.feedbackButton.Visibility = Visibility.Visible;
            }

            if (SystemInformation.Culture.ToString().ToUpper() == "ZH-CN")
            {
                if ((DateTime.Now - SystemInformation.FirstUseTime) > new TimeSpan(88, 0, 0, 0) || SystemInformation.TotalLaunchCount > 500)
                {
                    ADSe.Visibility = Visibility.Collapsed;
                }

                if (SystemInformation.IsFirstRun || SystemInformation.IsAppUpdated)
                {
                    Info.Visibility = Visibility.Visible;

                }
            }
            GetRemainingBalance();

            DataTransferManager dataTransferManager = DataTransferManager.GetForCurrentView();
            dataTransferManager.DataRequested += DataTransferManager_DataRequested;
            //读取设置确定工具栏的状态
            if (!Settings.IsShowToolBox)
            {
                Closeboard.Begin();
                Closeboard.SkipToFill();
            }
            else
            {
                Openboard.Begin();
                Openboard.SkipToFill();
            }
            //初始化 树
            InitializeTreeView();
        }

        private async void OnStartNav()
        {
            //刷新QA的Token字典
            await RefreshTokenDic();
            CurrentStorageItem = new StorageItem() { SpecialPath = SpecialPath.ThisPCRoot, DisplayName = ResourceLoader.GetForCurrentView("Resources").GetString("thisPC") };

            currentView = new IncrementalLoadingCollection<StorageItemSource, StorageItem>();

            dataGrid.ItemsSource = Data.currentViewData;
            Gv.ItemsSource = currentView;
        }
        private async void OnStartNav(string uri)
        {
            try
            {     //刷新QA的Token字典
                await RefreshTokenDic();
            }
            catch (Exception)
            {
            }
            currentView = new IncrementalLoadingCollection<StorageItemSource, StorageItem>();
            uri = uri.Replace("/", "\\");
            try
            {
                var fp = await StorageFolder.GetFolderFromPathAsync(uri);
                StorageItem storageItem = new StorageItem() { DisplayName = fp.DisplayName, IStorageItem = fp, Path = fp.Path, SpecialPath = SpecialPath.ThisPC };
                CurrentStorageItem = storageItem; //跳转到
            }
            catch (Exception)
            {
                var fp = await StorageFile.GetFileFromPathAsync(uri);
                var fpFolder = await fp.GetParentAsync();
                StorageItem storageItem = new StorageItem() { DisplayName = fp.DisplayName, IStorageItem = fp, Path = fp.Path, SpecialPath = SpecialPath.ThisPC };
                StorageItem storageItem2 = new StorageItem() { DisplayName = fpFolder.DisplayName, IStorageItem = fpFolder, Path = fpFolder.Path, SpecialPath = SpecialPath.ThisPC };
                CurrentStorageItem = storageItem2; //跳转到
                CurrentStorageItem = storageItem; //跳转到
            }
            IsNewEnable = true;


            dataGrid.ItemsSource = Data.currentViewData;
            Gv.ItemsSource = currentView;

        }

        //QA的Token字典
        Windows.Storage.AccessCache.StorageItemAccessList FAL = Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList;
        Dictionary<string, string> TokenDic = new Dictionary<string, string>();

        /// <summary>
        /// 刷新QA的Token字典
        /// </summary>
        /// <returns></returns>
        private async Task RefreshTokenDic()
        {
            ///读取FutureAccessList
            FAL = Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList;
            TokenDic.Clear();
            foreach (var item in FAL.Entries)
            {
                var Folder = await FAL.GetItemAsync(item.Token);
                TokenDic.Add(Folder.Path, item.Token);
            }
        }


        /// <summary>
        /// 剪贴板内容变化
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Clipboard_ContentChanged(object sender, object e)
        {

            ApbPaste.IsEnabled = false;
            IsTextInClipboard = false;
            IsStorageInClipboard = false;
            IsRtfInClipboard = false;
            try
            {
                if (CurrentStorageItem.SpecialPath != SpecialPath.ThisPC)
                {
                    return;
                }
            }
            catch (Exception)
            {


            }
            
            //确定剪贴板内容
            DataPackageView dataPackageView = Clipboard.GetContent();

            if (dataPackageView.Contains(StandardDataFormats.StorageItems))
            {
                IsStorageInClipboard = true;
                ApbPaste.IsEnabled = true;

            }
            else if (dataPackageView.Contains(StandardDataFormats.Text))
            {
                IsTextInClipboard = true;
            }
            else if (dataPackageView.Contains(StandardDataFormats.Rtf))
            {
                IsRtfInClipboard = true;
            }
        }

        private void CurrentView_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            try
            {
                ///获取文件数
                ItemCount.Text = Data.currentViewData.Count.ToString();
            }
            catch (Exception)
            {
            }
        }

        //当前文件
        private StorageItem _currentStorageItem;
        public StorageItem CurrentStorageItem
        {
            get => _currentStorageItem;
            set
            {
                try
                {
                    if (value == null)
                    {
                        ApbNewFolder.IsEnabled = false;
                        IsNewEnable = false;
                        _currentStorageItem = null;
                        return;
                    }

                    if (value.IStorageItem is StorageFolder sf)
                    {
                        //在文件夹里可以新建文件夹
                        ApbNewFolder.IsEnabled = true;
                        IsNewEnable = true;
                        ViewStack.Add(value);
                        ViewStackNext.Clear();
                        _currentStorageItem = value;
                        //设置导航栏
                        PathADV.StorageItem = value;

                    }

                    //打开文件/夹
                    var ta = OpenStorageItem(value);
                    ta.Start();
                    ta.Wait();

                    if (value.IStorageItem is StorageFolder sf2)
                    {
                        Task.Run(() =>
                        {
                            index.UpdateIndexInFolder(sf2);
                        });

                    }

                }
                catch (Exception)
                {

                }
            }
        }

        bool iStop = false;
        Task Ta = null;

        /// <summary>
        /// 处理打开文件
        /// </summary>
        /// <param name="f"></param>
        private async Task OpenStorageItem(StorageItem f)
        {
            if (f == null)
            {
                return;
            }
            if (f.Path != null)
            {
                await GenerateActivityAsync(f.DisplayName, "myexplorer:///sf/" + f.Path, f.Path);
            }
            //如果打开目录是根目录或者快速访问
            if (f.SpecialPath == SpecialPath.ThisPCRoot || f.SpecialPath == SpecialPath.Quick)
            {

                PathADV.StorageItem = f;
                ShowRootPage(f.SpecialPath);
                PathChanged(f);
                return;
            }

            if (f.IStorageItem is StorageFile sf)
            {
                if (sf.IsAvailable)//判断Onedrive文件是否可用
                {
                    if (!await Launcher.LaunchFileAsync(sf))
                    {
                        ///启动失败打开目录
                        FolderLauncherOptions launcherOptions = new FolderLauncherOptions();
                        launcherOptions.ItemsToSelect.Add(sf);
                        await Launcher.LaunchFolderAsync(await sf.GetParentAsync(), launcherOptions);
                        //显示提示
                        MessageDialog messageDialog = new MessageDialog(ResourceLoader.GetForCurrentView("Resources").GetString("NeedAllowMsg"));
                        await messageDialog.ShowAsync();
                    }
                }
                else
                {
                    //Onedrive文件不可用，启动失败打开目录
                    FolderLauncherOptions launcherOptions = new FolderLauncherOptions();
                    launcherOptions.ItemsToSelect.Add(sf);
                    await Launcher.LaunchFolderAsync(await sf.GetParentAsync(), launcherOptions);
                    //显示提示
                    MessageDialog messageDialog = new MessageDialog(ResourceLoader.GetForCurrentView("Resources").GetString("NeedOnedrive"));
                    await messageDialog.ShowAsync();
                }

            }
            else if (f.IStorageItem is StorageFolder s)
            {
                PathChanged(f);
                ChangeView(Settings.CurrentViewMode);
                //向视图加载新页面
                try
                {
                    iStop = true;
                    //缓加载
                    await Task.Delay(10);
                    iStop = false;
                    Data.currentViewData.Clear();
                    Enterboard.Begin();

                    Ta = Task.Run(async () =>
                              {
                                  for (uint i = 0; !iStop; i += Settings.LoaditemsCounts)
                                  {
                                      var list = await s.GetItemsAsync(i, Settings.LoaditemsCounts);
                                      if (list.Count == 0)
                                      {
                                          if (Data.currentViewData.Count == 0)
                                          {
                                              list = await s.GetItemsAsync();
                                              foreach (var Stitems in list)
                                              {
                                                  StorageItem storageItem = new StorageItem() { SpecialPath = SpecialPath.ThisPC, IStorageItem = Stitems, Path = Stitems.Path, DisplayName = Stitems.Name };
                                                  await DispatcherHelper.ExecuteOnUIThreadAsync(() =>
                                                    {
                                                        Data.currentViewData.Add(storageItem);
                                                    });
                                              }
                                          }

                                          break;
                                      }
                                      foreach (var Stitems in list)
                                      {
                                          StorageItem storageItem = new StorageItem() { SpecialPath = SpecialPath.ThisPC, IStorageItem = Stitems, Path = Stitems.Path, DisplayName = Stitems.Name };
                                          await DispatcherHelper.ExecuteOnUIThreadAsync(() =>
                                                   {
                                                       Data.currentViewData.Add(storageItem);
                                                   });
                                      }

                                      await Task.Delay(10);
                                  }

                                  iStop = false;
                              });
                    Ta.Start();
                    Ta.Wait();

                }
                catch (Exception)
                {

                }
            }

        }


        #region IS
        public bool IsStorageInClipboard { get => _isStorageInClipboard; set { _isStorageInClipboard = value; this.OnPropertyChanged(); } }
        public bool IsTextInClipboard { get => _isTextInClipboard; set { _isTextInClipboard = value; this.OnPropertyChanged(); } }
        public bool IsRtfInClipboard { get; set; }

        private bool _isNewEnable = false;
        private bool _isStorageInClipboard;

        public bool IsNewEnable { get => _isNewEnable; set { _isNewEnable = value; this.OnPropertyChanged(); } }

        #endregion

        /// <summary>
        /// 显示特殊页
        /// </summary>
        /// <param name="sp"></param>
        private async void ShowRootPage(SpecialPath sp)
        {
            var disk = System.IO.DriveInfo.GetDrives();

            IsNewEnable = false;
            if (sp == SpecialPath.ThisPCRoot)//显示Root
            {
                List<StorageItem> storageFiles = new List<StorageItem>();

                foreach (var item in disk)
                {
                    try
                    {
                        // Get lettter library.
                        StorageFolder Folder = await StorageFolder.GetFolderFromPathAsync(item.RootDirectory.FullName);
                        List<string> list = new List<string>
                        {
                            //list.Add("System.TotalFileFize");
                            "System.FreeSpace",
                            "System.Capacity"
                        };
                        var dc = await Folder.Properties.RetrievePropertiesAsync(list);

                        storageFiles.Add(new Disk()
                        {
                            SpecialPath = SpecialPath.ThisPC,
                            DisplayName = Folder.DisplayName,
                            IStorageItem = Folder,
                            FreeSpace = Convert.ToInt64(dc["System.FreeSpace"]),
                            Capacity = Convert.ToInt64(dc["System.Capacity"])
                        });

                    }
                    catch (Exception)
                    {
                    }
                }
                if (storageFiles.Count == 0)
                {
                    MessageDialog message = new MessageDialog(ResourceLoader.GetForCurrentView("Resources").GetString("NeedAllowTip"));
                    await message.ShowAsync();
                }
                else
                {
                    Data.currentViewData.Clear();
                    Gv.ItemsSource = Data.currentViewData;
                    foreach (var item in storageFiles)
                    {
                        Data.currentViewData.Add(item);
                    }
                    ChangeView(ViewMode.GVDrvice);
                }


            }
            else if (sp == SpecialPath.Quick)//显示快速访问
            {
                FAL = Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList;
                foreach (var item in FAL.Entries)
                {
                    var Folder = await FAL.GetItemAsync(item.Token);
                    Data.currentViewData.Add(new StorageItem() { SpecialPath = sp, DisplayName = Folder.Name, IStorageItem = Folder, Path = Folder.Path, Token = item.Token });
                }
                ChangeView(Settings.CurrentViewMode);
            }
            else
            {
            }
        }

        #region Tree
        //快速访问节点
        TreeViewNode QuickNode;

        /// <summary>
        /// 初始化树
        /// </summary>
        private async void InitializeTreeView()
        {
            sampleTreeView.RootNodes.Clear();
            ///快速访问
            try
            {
                StorageItem QuickFolder = new StorageItem() { DisplayName = ResourceLoader.GetForCurrentView("Resources").GetString("QuickAccess"), Path = "quick:", SpecialPath = SpecialPath.Quick };
                QuickNode = new TreeViewNode
                {
                    Content = QuickFolder,
                    IsExpanded = true,
                    HasUnrealizedChildren = true
                };
                sampleTreeView.RootNodes.Add(QuickNode);
                FillTreeNode(QuickNode);
            }
            catch (Exception)
            {
            }


            //// Get Pictures library.
            try
            {
                StorageFolder picturesFolder = KnownFolders.PicturesLibrary;
                StorageItem Picture = new StorageItem() { DisplayName = picturesFolder.DisplayName, IStorageItem = picturesFolder, Path = picturesFolder.Path, SpecialPath = SpecialPath.Picture };
                TreeViewNode pictureNode = new TreeViewNode
                {
                    Content = Picture,
                    IsExpanded = false,
                    HasUnrealizedChildren = true
                };
                sampleTreeView.RootNodes.Add(pictureNode);
            }
            catch (Exception)
            {
            }

            // Get Music library.
            try
            {
                StorageFolder musicFolder = KnownFolders.MusicLibrary;
                StorageItem music = new StorageItem() { DisplayName = musicFolder.DisplayName, IStorageItem = musicFolder, Path = musicFolder.Path, SpecialPath = SpecialPath.Music };
                TreeViewNode musicNode = new TreeViewNode
                {
                    Content = music,
                    IsExpanded = false,
                    HasUnrealizedChildren = true
                };
                sampleTreeView.RootNodes.Add(musicNode);
            }
            catch (Exception)
            {
            }

            try
            {
                //// Get Videos library.
                StorageFolder VideosFolder = KnownFolders.VideosLibrary;
                StorageItem Video = new StorageItem() { DisplayName = VideosFolder.DisplayName, IStorageItem = VideosFolder, Path = VideosFolder.Path, SpecialPath = SpecialPath.Video };
                TreeViewNode VideosNode = new TreeViewNode
                {
                    Content = Video,
                    IsExpanded = false,
                    HasUnrealizedChildren = true
                };
                sampleTreeView.RootNodes.Add(VideosNode);
            }
            catch (Exception)
            {
            }

            ///需要BFSA
            try
            {
                //      //// Get User library 目录.
                StorageFolder Folder = await KnownFolders.GetFolderForUserAsync(null, KnownFolderId.Objects3D);
                var folders = await Folder.GetParentAsync();

                //下载目录
                try
                {
                    StorageFolder DownloadFolder = await folders.GetFolderAsync("Downloads");
                    StorageItem Download = new StorageItem() { DisplayName = DownloadFolder.DisplayName, IStorageItem = DownloadFolder, Path = DownloadFolder.Path, SpecialPath = SpecialPath.ThisPC };
                    TreeViewNode DownloadNode = new TreeViewNode
                    {
                        Content = Download,
                        IsExpanded = false,
                        HasUnrealizedChildren = true
                    };
                    sampleTreeView.RootNodes.Add(DownloadNode);
                }
                catch (Exception)
                {
                }

                //文档库
                try
                {
                    StorageFolder DocumentsFolder = await folders.GetFolderAsync("Documents");
                    StorageItem Documents = new StorageItem() { DisplayName = DocumentsFolder.DisplayName, IStorageItem = DocumentsFolder, Path = DocumentsFolder.Path, SpecialPath = SpecialPath.ThisPC };
                    TreeViewNode DocumentsNode = new TreeViewNode
                    {
                        Content = Documents,
                        IsExpanded = false,
                        HasUnrealizedChildren = true
                    };
                    sampleTreeView.RootNodes.Add(DocumentsNode);
                }
                catch (Exception)
                {
                }

                //桌面
                try
                {
                    StorageFolder DesktopFolder = await folders.GetFolderAsync("Desktop");
                    StorageItem Desktop = new StorageItem() { DisplayName = DesktopFolder.DisplayName, IStorageItem = DesktopFolder, Path = DesktopFolder.Path, SpecialPath = SpecialPath.ThisPC };
                    TreeViewNode DesktopNode = new TreeViewNode
                    {
                        Content = Desktop,
                        IsExpanded = false,
                        HasUnrealizedChildren = true
                    };
                    sampleTreeView.RootNodes.Add(DesktopNode);
                }
                catch (Exception)
                {
                }

            }
            catch (Exception)
            {
            }

            ///此电脑
            TreeViewNode rNode = new TreeViewNode();
            StorageItem f = new StorageItem() { DisplayName = ResourceLoader.GetForCurrentView("Resources").GetString("thisPC"), Path = "root:", SpecialPath = SpecialPath.ThisPCRoot };
            rNode.Content = f;
            rNode.IsExpanded = false;
            rNode.HasUnrealizedChildren = true;
            sampleTreeView.RootNodes.Add(rNode);


            //      //// Get RemovableDevices.
            StorageFolder F = await KnownFolders.GetFolderForUserAsync(null, KnownFolderId.RemovableDevices);
            var fo = await F.GetFoldersAsync();
            foreach (var item in fo)
            {
                StorageFolder sf = item;
                if (item.Path != "")
                {
                    //如果可以获得目录，用BFSA的权限打开。
                    sf = await StorageFolder.GetFolderFromPathAsync(item.Path);
                }
                StorageItem fp = new StorageItem() { DisplayName = sf.DisplayName, Path = sf.Path, IStorageItem = sf, SpecialPath = SpecialPath.ThisPC };

                TreeViewNode Node = new TreeViewNode
                {
                    Content = fp,
                    IsExpanded = false,
                    HasUnrealizedChildren = true
                };
                sampleTreeView.RootNodes.Add(Node);
                FillTreeNode(Node);
            }

        }

        /// <summary>
        /// 填充树节点
        /// </summary>
        /// <param name="node"></param>
        private async void FillTreeNode(TreeViewNode node)
        {
            // Get the contents of the folder represented by the current tree node.
            // Add each item as a new child node of the node that's being expanded.
            List<IStorageItem> itemsList = new List<IStorageItem>();

            // Only process the node if it's a folder and has unrealized children.
            StorageFolder folder = null;

            //判断树有没有子节点
            if (node.HasUnrealizedChildren == true)
            {
                var curr = (node.Content as StorageItem);

                ///如果是根目录，遍历A-Z
                if (curr.SpecialPath == SpecialPath.ThisPCRoot)
                {
                    for (char i = 'A'; i <= 'Z'; i++)
                    {
                        try
                        {
                            // Get lettter library.
                            StorageFolder Folder = await StorageFolder.GetFolderFromPathAsync(i + ":\\");
                            itemsList.Add(Folder);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }

                else if (curr.SpecialPath == SpecialPath.Quick)///如果是快速访问
                {
                    var FAL = Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList;
                    foreach (var item in FAL.Entries)
                    {
                        itemsList.Add(await FAL.GetItemAsync(item.Token));
                    }
                }
                else
                {
                    folder = (node.Content as StorageItem).IStorageItem as StorageFolder;
                    foreach (var item in await folder.GetItemsAsync())
                    {
                        itemsList.Add(item);
                    }
                }
            }


            if (itemsList.Count == 0)
            {
                // The item is a folder, but it's empty. Leave HasUnrealizedChildren = true so
                // that the chevron appears, but don't try to process children that aren't there.
                return;
            }

            foreach (var item in itemsList)
            {
                var newNode = new TreeViewNode();

                if (item is StorageFolder sf)
                {
                    StorageItem storageItem = new StorageItem() { SpecialPath = SpecialPath.ThisPC, DisplayName = sf.DisplayName, IStorageItem = sf, Path = sf.Path };

                    newNode.Content = storageItem;

                    var list = await sf.GetFoldersAsync(Windows.Storage.Search.CommonFolderQuery.DefaultQuery, 0, 1);
                    if (list.Count > 0)
                    {
                        // If the item is a folder, set HasUnrealizedChildren to true. 
                        // This makes the collapsed chevron show up.
                        newNode.HasUnrealizedChildren = true;
                        newNode.IsExpanded = false;
                    }

                    node.Children.Add(newNode);
                }
                else
                {
                    // Item is StorageFile. No processing needed for this scenario.
                }

            }
            // Children were just added to this node, so set HasUnrealizedChildren to false.
            //不默认展开节点
            node.HasUnrealizedChildren = false;
            itemsList.Clear();
        }

        /// <summary>
        /// 展开节点填充
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        private void SampleTreeView_Expanding(TreeView sender, TreeViewExpandingEventArgs args)
        {
            if (args.Node.HasUnrealizedChildren && args.Node.Children.Count == 0)
            {
                FillTreeNode(args.Node);
            }
        }

        /// <summary>
        /// 关闭节点回收
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        private void SampleTreeView_Collapsed(TreeView sender, TreeViewCollapsedEventArgs args)
        {
            args.Node.HasUnrealizedChildren = true;
            if (args.Node.Children.Count > Settings.UnRreleaseTreeMoreThan || args.Node.Content is StorageItem)
            {
                return;
            }
            args.Node.Children.Clear();
        }

        /// <summary>
        /// 点击节点打开
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        private void SampleTreeView_ItemInvoked(TreeView sender, TreeViewItemInvokedEventArgs args)
        {
            var node = args.InvokedItem as TreeViewNode;
            Data.currentViewData.Clear();
            //获得节点目录
            var item = node.Content as StorageItem;

            CurrentStorageItem = item;
        }

        #endregion

        /// <summary>
        /// 双击文件打开
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void StackPanel_DoubleTapped(object sender, Windows.UI.Xaml.Input.DoubleTappedRoutedEventArgs e)
        {
            try
            {
                var sf = (sender as StackPanel).Tag as StorageItem;
                sf.SpecialPath = SpecialPath.ThisPC;
                CurrentStorageItem = sf;
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// 文件搜索
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="args"></param>
        private async void SearchTB_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
        {

            var a = await index.Queue(CurrentStorageItem.IStorageItem as StorageFolder, sender.Text);
            Data.currentViewData.Clear();
            foreach (var item in a)
            {
                Data.currentViewData.Add(item);
            }

            //激活等待圈
            SearchPr.IsActive = true;
            StorageFolder storageFolder = CurrentStorageItem.IStorageItem as StorageFolder;
            try
            {
                QueryOptions queryOptions = new QueryOptions() { ApplicationSearchFilter = sender.Text, FolderDepth = FolderDepth.Deep };

                var res = storageFolder.CreateItemQueryWithOptions(queryOptions);
                var search = await res.GetItemsAsync();
                Data.currentViewData.Clear();
                foreach (var sf in search)
                {
                    StorageItem storageItem = new StorageItem() { SpecialPath = SpecialPath.ThisPC, DisplayName = sf.Name, IStorageItem = sf, Path = sf.Path };
                    Data.currentViewData.Add(storageItem);
                }
            }
            catch (Exception)
            {

                MessageDialog messageDialog = new MessageDialog("不合法的搜索");
                await messageDialog.ShowAsync();
            }
            SearchPr.IsActive = false;
        }

        private async void SearchTB_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            try
            {
                var a = await index.Queue(CurrentStorageItem.IStorageItem as StorageFolder, sender.Text);

                foreach (var item in a)
                {
                    if (item.IStorageItem.Name.Contains(sender.Text))
                    {
                        sender.Items.Add(item.IStorageItem.Name);
                    }
                }
            }
            catch (Exception)
            {


            }

        }
        #region  文件操作

        /// <summary>
        /// 复制文件
        /// </summary>
        /// <param name="Selected"></param>
        private void CopyFile(IList<StorageItem> Selected)
        {
            DataPackage dataPackage = new DataPackage
            {
                RequestedOperation = DataPackageOperation.Copy
            };
            List<IStorageItem> list = new List<IStorageItem>();

            //遍历选中项，添加到剪贴板
            foreach (StorageItem item in Selected)
            {
                list.Add(item.IStorageItem);
            }
            dataPackage.SetStorageItems(list);
            Clipboard.SetContent(dataPackage);
        }
        private void CopyFile(StorageItem Selected)
        {
            DataPackage dataPackage = new DataPackage
            {
                RequestedOperation = DataPackageOperation.Copy
            };
            List<IStorageItem> list = new List<IStorageItem>
            {
                Selected.IStorageItem
            };
            dataPackage.SetStorageItems(list);
            Clipboard.SetContent(dataPackage);
        }

        /// <summary>
        /// Share文件
        /// </summary>
        /// <param name="Selected"></param>
        private void ShareFile()
        {
            DataTransferManager.ShowShareUI();
        }

        private void DataTransferManager_DataRequested(DataTransferManager sender, DataRequestedEventArgs args)
        {
            DataRequest request = args.Request;
            List<IStorageItem> list = new List<IStorageItem>();

            //遍历选中项，添加到剪贴板
            foreach (StorageItem item in SelectedItems)
            {
                list.Add(item.IStorageItem);
            }
            request.Data.Properties.Title = "Share";
            if (SelectedItems.Count > 1)
            {
                request.Data.Properties.Description = SelectedItem.DisplayName;
            }
            else
            {
                request.Data.Properties.Description = SelectedItem.DisplayName + " ...";
            }
            request.Data.SetStorageItems(list);
        }

        //剪切文件
        private void CutFile(IList<StorageItem> Selected)
        {
            DataPackage dataPackage = new DataPackage
            {
                RequestedOperation = DataPackageOperation.Move
            };
            List<IStorageItem> list = new List<IStorageItem>();

            //遍历选中项，添加到剪贴板
            foreach (StorageItem item in Selected)
            {
                list.Add(item.IStorageItem);
            }
            dataPackage.SetStorageItems(list);
            Clipboard.SetContent(dataPackage);

            //遍历选中项，添加到剪贴板
            foreach (StorageItem item in Selected)
            {
                Data.currentViewData.Remove(item);

            }

        }
        private void CutFile(StorageItem Selected)
        {
            DataPackage dataPackage = new DataPackage
            {
                RequestedOperation = DataPackageOperation.Move
            };
            List<IStorageItem> list = new List<IStorageItem>
            {
                Selected.IStorageItem
            };
            dataPackage.SetStorageItems(list);
            Clipboard.SetContent(dataPackage);
            Data.currentViewData.Remove(Selected);
        }

        //删除文件
        private async Task DelFile(StorageItem sender, StorageDeleteOption storageDeleteOption)
        {
            try
            {
                SearchPr.IsActive = true;
                await sender.IStorageItem.DeleteAsync(storageDeleteOption);
                Data.currentViewData.Remove(sender);
            }
            catch (Exception ex)
            {
                MessageDialog messageDialog = new MessageDialog(ex.Message, "Error")
                {
                    Options = MessageDialogOptions.None
                };
                await messageDialog.ShowAsync();
            }
            SearchPr.IsActive = false;
        }
        private async Task DelFile(IList<StorageItem> sender, StorageDeleteOption storageDeleteOption)
        {
            int len = sender.Count;
            for (int i = 0; i < len; i++)
            {
                var item = sender[0];
                try
                {
                    SearchPr.IsActive = true;
                    await item.IStorageItem.DeleteAsync(storageDeleteOption);
                    Data.currentViewData.Remove(item);
                }
                catch (Exception ex)
                {
                    MessageDialog messageDialog = new MessageDialog(ex.Message, "Error")
                    {
                        Options = MessageDialogOptions.None
                    };
                    await messageDialog.ShowAsync();
                }
                SearchPr.IsActive = false;
            }


        }

        //固定到QA
        private async Task PinFile(StorageItem sender)
        {
            try
            {
                //await sender.DeleteAsync(storageDeleteOption);
                var FAL = Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList;
                FAL.Add(sender.IStorageItem);
            }
            catch (Exception ex)
            {
                MessageDialog messageDialog = new MessageDialog(ex.Message, "Error")
                {
                    Options = MessageDialogOptions.None
                };
                await messageDialog.ShowAsync();
            }
            FillTreeNode(QuickNode);
        }
        private async Task PinFile(IList<StorageItem> sender)
        {
            var FAL = Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList;

            foreach (var item in sender)
            {
                try
                {
                    item.Token = FAL.Add(item.IStorageItem);

                    //Settings.FALDIC.Add(item, );
                }
                catch (Exception ex)
                {
                    MessageDialog messageDialog = new MessageDialog(ex.Message, "Error")
                    {
                        Options = MessageDialogOptions.None
                    };
                    await messageDialog.ShowAsync();
                }
            }

            FillTreeNode(QuickNode);
        }

        //解除固定到QA
        private async Task UnPinFile(StorageItem sender)
        {
            try
            {
                //await sender.DeleteAsync(storageDeleteOption);
                await RefreshTokenDic();
                FAL.Remove(sender.Token);
                sender.Token = "";
            }
            catch (Exception ex)
            {
                MessageDialog messageDialog = new MessageDialog(ex.Message, "Error")
                {
                    Options = MessageDialogOptions.None
                };
                await messageDialog.ShowAsync();
            }
            FillTreeNode(QuickNode);
        }

        private async Task UnPinFile(IList<StorageItem> sender)
        {
            var FAL = Windows.Storage.AccessCache.StorageApplicationPermissions.FutureAccessList;

            foreach (var item in sender)
            {
                try
                {
                    await UnPinFile(item);
                    if (CurrentStorageItem.SpecialPath == SpecialPath.Quick)
                    {
                        Data.currentViewData.Remove(item);
                    }

                }
                catch (Exception ex)
                {
                    MessageDialog messageDialog = new MessageDialog(ex.Message, "Error")
                    {
                        Options = MessageDialogOptions.None
                    };
                    await messageDialog.ShowAsync();
                }

            }
            QuickNode.Children.Clear();
            FillTreeNode(QuickNode);
        }

        //黏贴
        private async Task PatseFile()
        {
            DataPackageView dataPackageView = Clipboard.GetContent();
            if (dataPackageView.Contains(StandardDataFormats.StorageItems))
            {
                var st = await dataPackageView.GetStorageItemsAsync();
                //从剪贴板获得文件
                foreach (var item in st)
                {
                    try
                    {
                        //呼叫黏贴窗口
                        CoreApplicationView newView = CoreApplication.CreateNewView();
                        int newViewId = 0;

                        await newView.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                        {
                            Frame frame = new Frame();
                            //Frame.Width = 800;
                            //Frame.Height = 500;
                            frame.Navigate(typeof(CopyPage), new FileCopyModel() { ApplicationView = newView, Sourec = item, Dest = (StorageFolder)CurrentStorageItem.IStorageItem });
                            Window.Current.Content = frame;
                            // You have to activate the window in order to show it later.
                            Window.Current.Activate();
                            newViewId = ApplicationView.GetForCurrentView().Id;
                        });
                        //打开窗口
                        bool viewShown = await ApplicationViewSwitcher.TryShowAsStandaloneAsync(newViewId);

                        //在视图添加文件
                        StorageItem storageItem = new StorageItem() { SpecialPath = SpecialPath.ThisPC, DisplayName = item.Name, IStorageItem = item, Path = item.Path };
                        Data.currentViewData.Add(storageItem);
                    }
                    catch (Exception ex)
                    {

                        MessageDialog messageDialog = new MessageDialog(ex.Message, "Error")
                        {
                            Options = MessageDialogOptions.None
                        };
                        await messageDialog.ShowAsync();
                    }
                }
            }
        }

        //Hash
        private static async Task ShowHashPage(StorageItem s, List<Hash> h)
        {
            try
            {
                //呼叫黏贴窗口
                CoreApplicationView newView = CoreApplication.CreateNewView();
                int newViewId = 0;
                var argument = new FileHashModel() { ApplicationView = newView, Sourec = s.IStorageItem, HashType = h };
                await newView.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    Frame frame = new Frame();


                    Window.Current.Content = frame;
                    frame.Navigate(typeof(HashPage), argument);
                    // You have to activate the window in order to show it later.
                    Window.Current.Activate();
                    newViewId = ApplicationView.GetForCurrentView().Id;
                });
                //打开窗口
                bool viewShown = await ApplicationViewSwitcher.TryShowAsStandaloneAsync(newViewId);

            }
            catch (Exception ex)
            {

                MessageDialog messageDialog = new MessageDialog(ex.Message, "Error")
                {
                    Options = MessageDialogOptions.None
                };
                await messageDialog.ShowAsync();
            }
        }

        //重命名
        private async Task RenameStorageItem(StorageItem newFolder)
        {
            Rename rename = new Rename
            {
                OldName = newFolder.IStorageItem.Name,
                Tag = newFolder.IStorageItem
            };
            rename.Unloaded += Rename_Unloaded;
            await rename.ShowAsync();
        }

        //检测复制窗口关闭
        private void NewView_HostedViewClosing(CoreApplicationView sender, HostedViewClosingEventArgs args)
        {
            OpenStorageItem(CurrentStorageItem);
        }

        #endregion

        #region 上下文菜单
        private async void EmailShare_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;

            var emailMessage = new Windows.ApplicationModel.Email.EmailMessage();
            emailMessage.Attachments.Add(new Windows.ApplicationModel.Email.EmailAttachment(s.IStorageItem.Name, (s.IStorageItem as StorageFile)));
            await Windows.ApplicationModel.Email.EmailManager.ShowComposeNewEmailAsync(emailMessage);

        }

        private void WifiShare_Click(object sender, RoutedEventArgs e)
        {

            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;

            WiFiShare WifiShare = new WiFiShare() { Visibility = Visibility.Collapsed, StorageItem = s };
            PopViewer.Children.Clear();
            PopViewer.Children.Add(WifiShare);
            WifiShare.Visibility = Visibility.Visible;
        }


        /// <summary>
        /// 固定到开始菜单
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void MenuPinSS_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;

            // Construct a unique tile ID, which you will need to use later for updating the tile
            string tileId = "File" + s.GetHashCode();
            // Use a display name you like
            string displayName = s.DisplayName;
            // Provide all the required info in arguments so that when user
            // clicks your tile, you can navigate them to the correct content
            string arguments = "action=open=" + s.Path;
            StorageItemThumbnail img;
            if (s.IStorageItem is StorageFile sf)
            {
                img = await sf.GetThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.SingleItem);
            }
            else
            {
                var sf1 = s.IStorageItem as StorageFolder;
                img = await sf1.GetThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.SingleItem);
            }

            DataReader read = new DataReader(img.GetInputStreamAt(0));
            await read.LoadAsync((uint)img.Size);
            byte[] temp = new byte[img.Size];
            read.ReadBytes(temp);

            var folder = await ApplicationData.Current.LocalFolder.CreateFolderAsync("Tiles", CreationCollisionOption.OpenIfExists);
            var file = await folder.CreateFileAsync(s.GetHashCode().ToString() + ".png");

            await FileIO.WriteBytesAsync(file, temp);
            string link = "ms-appdata:///local" + file.Path.Replace(ApplicationData.Current.LocalFolder.Path, "");
            link = link.Replace("\\", "/");
            // Initialize the tile with required arguments
            SecondaryTile tile = new SecondaryTile(tileId, displayName, arguments, new Uri(link), TileSize.Default);
            tile.VisualElements.ShowNameOnSquare150x150Logo = true;
            tile.VisualElements.Square310x310Logo = new Uri(link);
            bool isPinned = await tile.RequestCreateAsync();
        }


        /// <summary>
        /// 以文本黏贴
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void MenuPasteAs_Click(object sender, RoutedEventArgs e)
        {
            DataPackageView dataPackageView = Clipboard.GetContent();
            if (dataPackageView.Contains(StandardDataFormats.Text))
            {
                var st = await dataPackageView.GetTextAsync();
                var file = await (CurrentStorageItem.IStorageItem as StorageFolder).CreateFileAsync("Text.txt", CreationCollisionOption.GenerateUniqueName);
                using (var Stream = await file.OpenAsync(FileAccessMode.ReadWrite))
                {
                    using (DataWriter dataWriter = new DataWriter(Stream))
                    {
                        dataWriter.WriteString(st);
                        await dataWriter.FlushAsync();
                        await dataWriter.StoreAsync();
                    }

                }
            }
            OpenStorageItem(CurrentStorageItem);
        }



        /// <summary>
        /// 视图变化
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void View_Click(object sender, RoutedEventArgs e)
        {
            var tag = sender as ToggleMenuFlyoutItem;
            if (tag.IsChecked)
            {
                big.IsChecked = false;
                middle.IsChecked = false;
                small.IsChecked = false;
                list.IsChecked = false;
                tag.IsChecked = true;
                switch (tag.Name)
                {
                    case "big": ChangeView(ViewMode.GVLarge); break;
                    case "small": ChangeView(ViewMode.GVSmall); break;
                    case "middle": ChangeView(ViewMode.GVSingle); break;
                    case "list": ChangeView(ViewMode.DV); break;
                }
            }
            else if (!big.IsChecked && !middle.IsChecked && !small.IsChecked)
            {
                ChangeView(Settings.CurrentViewMode);
            }
        }

        /// <summary>
        /// 打开方式
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void MenuFlyoutItemAs_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            if (t.Tag is StorageItem s)
            {
                if (s.IStorageItem is StorageFile)//是文件打开打开方式选择
                {
                    LauncherOptions launcherOptions = new LauncherOptions
                    {
                        DisplayApplicationPicker = true
                    };
                    await Launcher.LaunchFileAsync(s.IStorageItem as StorageFile, launcherOptions);
                }
                else//是文件夹，在资源管理器打开
                {
                    await Launcher.LaunchFolderAsync(s.IStorageItem as StorageFolder);
                }
            }
            else
            {
                try
                {
                    LauncherOptions launcherOptions = new LauncherOptions
                    {
                        DisplayApplicationPicker = true
                    };
                    foreach (StorageItem item in SelectedItems)//支持打开多项
                    {
                        if (item.IStorageItem is StorageFile storageFile)
                        {
                            await Launcher.LaunchFileAsync(storageFile, launcherOptions);
                        }
                        else if (item.IStorageItem is StorageFolder storageFolder)
                        {
                            await Launcher.LaunchFolderAsync(item.IStorageItem as StorageFolder);
                        }
                    }
                }
                catch (Exception)
                {
                }


            }
        }

        #region Hash

        /// <summary>
        /// Hash All
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void HAll_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;
            await ShowHashPage(s, new List<Hash>() { Hash.Sha1, Hash.sha256, Hash.MD5, Hash.SHA512, Hash.SHA384 });
        }

        private async void HSha256_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;

            await ShowHashPage(s, new List<Hash>() { Hash.sha256 });
        }

        private async void HSha1_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;
            await ShowHashPage(s, new List<Hash>() { Hash.Sha1 });
        }

        private async void HMD5_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;
            await ShowHashPage(s, new List<Hash>() { Hash.MD5 });
        }

        private async void HSha512_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;
            await ShowHashPage(s, new List<Hash>() { Hash.SHA512 });
        }

        private async void HSha384_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;
            await ShowHashPage(s, new List<Hash>() { Hash.SHA384 });
        }
        #endregion

        /// <summary>
        /// 普通打开
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void MenuFlyoutItem_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var sf = (sender as StackPanel).Tag as StorageItem;
                sf.SpecialPath = SpecialPath.ThisPC;
                CurrentStorageItem = sf;
            }
            catch (Exception)
            {
                var sf = (sender as MenuFlyoutItem).Tag as StorageItem;
                sf.SpecialPath = SpecialPath.ThisPC;
                CurrentStorageItem = sf;
            }
        }

        /// <summary>
        /// 删除
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void MenuDel_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;

            //如果选中项包含点击项，进行Del
            if (SelectedItems.Count == 0)
            {
                await DelFile(s, StorageDeleteOption.Default);
            }
            else
            {
                if (SelectedItems.Contains(s))
                {
                    try
                    {
                        List<StorageItem> sm = new List<StorageItem>();
                        foreach (var item in SelectedItems)
                        {
                            sm.Add(item as StorageItem);
                        }
                        await DelFile(sm, StorageDeleteOption.Default);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    //取消选中
                    Gv.SelectedIndex = -1;
                }
            }
        }

        /// <summary>
        /// 复制
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;
            List<StorageItem> Selected = new List<StorageItem>();
            foreach (StorageItem item in SelectedItems)
            {
                Selected.Add(item);
            };
            //如果选中项包含点击项，进行Copy
            if (Selected.Count == 0)
            {
                CopyFile(s);
            }
            else
            {
                if (Selected.Contains(s))
                {
                    CopyFile(Selected);
                }
                else
                {
                    //取消选中
                    Gv.SelectedIndex = -1;
                }
            }

        }

        /// <summary>
        /// 黏贴
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void Pat_Click(object sender, RoutedEventArgs e)
        {
            await PatseFile();
        }

        //重命名
        private async void ReName_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;

            //取消选中
            Gv.SelectedIndex = -1;
            await RenameStorageItem(s);
        }

        //刷新
        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            OpenStorageItem(CurrentStorageItem);
        }

        /// <summary>
        /// 打开属性页
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void SXD_Click(object sender, RoutedEventArgs e)
        {
            var t = sender as MenuFlyoutItem;
            var s = t.Tag as StorageItem;
            SXD sd = new SXD(s);
            await sd.ShowAsync();
        }
        #endregion

        /// <summary>
        /// 重命名完成，刷新
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Rename_Unloaded(object sender, RoutedEventArgs e)
        {
            try
            {
                var t = sender as Rename;
                var s = t.Tag as StorageItem;
                int i = Data.currentViewData.IndexOf(s);
                Data.currentViewData.Remove(s);
                Data.currentViewData.Insert(i, s);
            }
            catch (Exception)
            {

            }

        }

        /// <summary>
        /// 选中文件变化
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void Gv_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectedItems.Clear();
            //更新选中文件
            if (Gv.Visibility != Visibility.Collapsed)
            {
                SelectedItem = Gv.SelectedItem as StorageItem;
                foreach (StorageItem item in Gv.SelectedItems)
                {
                    SelectedItems.Add(item);
                }
            }
            else
            {
                SelectedItem = dataGrid.SelectedItem as StorageItem;

                foreach (StorageItem item in dataGrid.SelectedItems)
                {

                    SelectedItems.Add(item);
                }
            }
            try
            {
                await RefreshTokenDic();
            }
            catch (Exception)
            {
            }
            //更新FAL

            //确定Pin按钮
            if (SelectedItem != null)
            {
                if (TokenDic.ContainsKey(SelectedItem.IStorageItem.Path) || (SelectedItem).Token != null)
                {
                    if ((SelectedItem).Token != null || FAL.ContainsItem(TokenDic[(SelectedItem).Path]))
                    {
                        ApbPin.IsEnabled = true;
                        ApbPin.Icon = new SymbolIcon(Symbol.UnPin);
                    }
                }
                else
                {
                    ApbPin.IsEnabled = true;
                    ApbPin.Icon = new SymbolIcon(Symbol.Pin);
                }
            }

            //下方选中提示
            SelectedItemCount.Text = String.Format(ResourceLoader.GetForCurrentView("Resources").GetString("SelectItems"), SelectedItems.Count.ToString());

            //根据文件选中数量和类型确定按钮是否工作
            if (SelectedItem == null || SelectedItem.SpecialPath == SpecialPath.ThisPCRoot || IsNewEnable == false || SelectedItem.SpecialPath == SpecialPath.Quick)
            {
                ApbCopy.IsEnabled = false;
                ApbCut.IsEnabled = false;
                ApbDel.IsEnabled = false;
                ApbRename.IsEnabled = false;

            }
            else
            {
                if (SelectedItems.Count == 1)
                {
                    ApbCopy.IsEnabled = true;
                    ApbCut.IsEnabled = true;
                    ApbDel.IsEnabled = true;
                    ApbOpen.IsEnabled = true;
                    ApbRename.IsEnabled = true;
                    ApbPin.IsEnabled = true;
                    ApbShare.IsEnabled = true;

                }
                else if (SelectedItems.Count > 1)
                {

                    ApbCopy.IsEnabled = true;
                    ApbCut.IsEnabled = true;
                    ApbDel.IsEnabled = true;
                    ApbOpen.IsEnabled = true;
                    ApbRename.IsEnabled = false;
                    ApbPin.IsEnabled = true;
                    ApbPin.IsEnabled = false;
                    ApbShare.IsEnabled = true;
                }
                else
                {
                    ApbPin.IsEnabled = false;
                    ApbCopy.IsEnabled = false;
                    ApbCut.IsEnabled = false;
                    ApbDel.IsEnabled = false;
                    ApbOpen.IsEnabled = false;
                    ApbRename.IsEnabled = false;
                    ApbPin.IsEnabled = false;
                    ApbShare.IsEnabled = false;
                }
            }


            ///计算选中文件大小
            double allSize = 0;
            try
            {
                foreach (StorageItem item in SelectedItems)
                {
                    if (item.IStorageItem is StorageFile storage)
                    {
                        var Pro = await storage.GetBasicPropertiesAsync();
                        allSize += Pro.Size;
                    }
                    else
                    {
                        return;
                    }
                }
            }
            catch (Exception)
            {
            }
            //转换为友好的显示
            try
            {
                if (allSize > 0)
                {
                    int i = 0;
                    for (; allSize > 1024; i++)
                    {
                        allSize /= 1024;
                    }
                    SelectedItemCount.Text += "\t " + allSize.ToString("F2") + ((DataSize)i).ToString();
                }
            }
            catch (Exception)
            {
            }

        }

        #region 导航栏

        /// <summary>
        /// 返回到前一个文件夹
        /// </summary>
        public void StackBack()
        {
            if (ViewStack.Count > 1)
            {
                //向前进栈添加并移除返回栈
                var value = ViewStack[ViewStack.Count - 1];
                ViewStackNext.Add(value);
                ViewStack.Remove(value);
                value = ViewStack[ViewStack.Count - 1];
                //设置导航栏
                PathADV.StorageItem = value;
                try
                { //打开
                    _currentStorageItem = value;
                    OpenStorageItem(value);
                }
                catch (Exception)
                {
                    ShowRootPage(SpecialPath.ThisPC);
                    _currentStorageItem = null;
                    ViewStack.Remove(value);
                }
            }
        }

        /// <summary>
        /// 前进到后一个文件夹
        /// </summary>
        public void StackNext()
        {
            if (ViewStackNext.Count > 0)
            {
                var value = ViewStackNext[ViewStackNext.Count - 1];
                try
                {
                    ViewStack.Add(value as StorageItem);
                    _currentStorageItem = value;
                    PathADV.StorageItem = value;
                    OpenStorageItem(value);
                    ViewStackNext.Remove(value);
                }
                catch (Exception)
                {
                    ShowRootPage(SpecialPath.ThisPC);
                    _currentStorageItem = null;
                    ViewStackNext.Remove(value);
                }
            }
        }

        /// <summary>
        /// 前进栈变化，确定按钮显示
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ViewStackNext_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (ViewStackNext.Count > 0)
            {
                ForwardAP.IsEnabled = true;
            }
            else
            {
                ForwardAP.IsEnabled = false;
            }
        }

        /// <summary>
        /// 后退栈变化，添加上下文菜单和按钮变化
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ViewStack_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (ViewStack.Count > 1)
            {
                BackAP.IsEnabled = true;
                backflyout.Items.Clear();
                foreach (var item in ViewStack)
                {
                    MenuFlyoutItem menuFlyoutItem = new MenuFlyoutItem
                    {
                        Text = item.DisplayName,
                        Tag = item
                    };
                    menuFlyoutItem.Click += MenuFlyoutItem_Click;
                    backflyout.Items.Add(menuFlyoutItem);
                }
            }
            else
            {
                BackAP.IsEnabled = false;
            }
        }


        /// <summary>
        /// 返回到父目录
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void UpFolderButton_Click(object sender, RoutedEventArgs e)
        {
            if (CurrentStorageItem.IStorageItem is StorageFolder sf)
            {
                var SFP = await sf.GetParentAsync();
                if (SFP != null)
                {
                    CurrentStorageItem = new StorageItem() { IStorageItem = SFP, SpecialPath = SpecialPath.ThisPC, DisplayName = SFP.DisplayName, Path = SFP.Path };
                }
                else
                {
                    CurrentStorageItem = new StorageItem() { SpecialPath = SpecialPath.ThisPCRoot, DisplayName = ResourceLoader.GetForCurrentView("Resources").GetString("thisPC") };
                }
            }
            else
            {
            }
        }

        /// <summary>
        /// 导航栏内容改变，改变当前视图
        /// </summary>
        private void PathADV_PathChanged()
        {
            var sf = PathADV.StorageItem;
            try
            {
                _currentStorageItem = sf;
                ApbNewFolder.IsEnabled = true;
                OpenStorageItem(sf);
            }
            catch (Exception)
            {
                ShowRootPage(SpecialPath.ThisPC);
                _currentStorageItem = null;
                ApbNewFolder.IsEnabled = false;
            }
        }

        //前进后退
        private void AppBarButton_Click(object sender, RoutedEventArgs e)
        {
            StackBack();
        }

        private void AppBarButton_Click_1(object sender, RoutedEventArgs e)
        {
            StackNext();
        }

        #endregion

        #region New
        private async void NEWFolder_Click(object sender, RoutedEventArgs e)
        {
            var newFolder = await (CurrentStorageItem.IStorageItem as StorageFolder).CreateFolderAsync("新建文件夹", CreationCollisionOption.GenerateUniqueName);
            var newone = new StorageItem() { SpecialPath = SpecialPath.ThisPC, IStorageItem = newFolder, Path = newFolder.Path, DisplayName = newFolder.DisplayName };
            Data.currentViewData.Add(newone);
            await RenameStorageItem(newone);
        }

        private async void NEWText_Click(object sender, RoutedEventArgs e)
        {
            var newText = await (CurrentStorageItem.IStorageItem as StorageFolder).CreateFileAsync("新建文本文件.txt", CreationCollisionOption.GenerateUniqueName);
            var newone = new StorageItem() { SpecialPath = SpecialPath.ThisPC, IStorageItem = newText, Path = newText.Path, DisplayName = newText.DisplayName };
            Data.currentViewData.Add(newone);
            await RenameStorageItem(newone);
        }
        #endregion

        #region Drag

        private void Gv_DragOver(object sender, DragEventArgs e)
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
        }

        //在GV上释放
        private async void Gv_Drop(object sender, DragEventArgs e)
        {
            if (e.DataView.Contains(StandardDataFormats.StorageItems))
            {
                var items = await e.DataView.GetStorageItemsAsync();
                if (items.Count > 0)
                {
                    foreach (var item in items)
                    {
                        CoreApplicationView newView = CoreApplication.CreateNewView();
                        int newViewId = 0;
                        await newView.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                        {
                            Frame frame = new Frame();
                            frame.Navigate(typeof(CopyPage), new FileCopyModel() { ApplicationView = newView, Sourec = item, Dest = (StorageFolder)CurrentStorageItem.IStorageItem });
                            Window.Current.Content = frame;
                            // You have to activate the window in order to show it later.
                            Window.Current.Activate();
                            newViewId = ApplicationView.GetForCurrentView().Id;

                        });
                        bool viewShown = await ApplicationViewSwitcher.TryShowAsStandaloneAsync(newViewId);
                        //newView.HostedViewClosing += NewView_HostedViewClosing;
                    }
                    Refresh_Click(sender, e);
                }
            }
        }

        //GV内容拖拽
        private void Gv_DragItemsStarting(object sender, DragItemsStartingEventArgs e)
        {
            if (e.Items.Count > 0)
            {
                e.Data.RequestedOperation = DataPackageOperation.Copy;
                List<IStorageItem> f = new List<IStorageItem>();

                foreach (StorageItem item in e.Items)
                {
                    f.Add(item.IStorageItem);
                }
                e.Data.SetStorageItems(f);
            }
        }

        #endregion

        #region ToolBox

        //打开关闭工具栏
        public void AppBarButton_Click_2(object sender, RoutedEventArgs e)
        {
            ChangeToolbox();
        }

        public void ChangeToolbox()
        {
            if (Settings.IsShowToolBox == true)
            {
                Settings.IsShowToolBox = false;
                Closeboard.Begin();
            }
            else
            {
                Settings.IsShowToolBox = true;
                Openboard.Begin();
            }
        }

        #region ExtName
        private void CheckBox_Checked(object sender, RoutedEventArgs e)
        {
            Settings.IsShowExtName = true;
            Refresh_Click(sender, e);
        }

        private void CheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            Settings.IsShowExtName = false;
            Refresh_Click(sender, e);
        }

        private void CheckBox_Loaded(object sender, RoutedEventArgs e)
        {
            (sender as CheckBox).IsChecked = Settings.IsShowExtName;
        }
        #endregion

        #region SelectBox

        //多选
        private void CheckBox2_Checked(object sender, RoutedEventArgs e)
        {
            Settings.IsShowMutiSelectBox = true;
            Gv.SelectionMode = ListViewSelectionMode.Multiple;
        }

        private void CheckBox2_Unchecked(object sender, RoutedEventArgs e)
        {
            Settings.IsShowMutiSelectBox = false;
            Gv.SelectionMode = ListViewSelectionMode.Extended;
            dataGrid.Columns[0].Visibility = Visibility.Collapsed;
        }

        private void CheckBox2_Loaded(object sender, RoutedEventArgs e)
        {
            (sender as CheckBox).IsChecked = Settings.IsShowMutiSelectBox;
        }

        #endregion

        //分享
        private void ApbShare_Click(object sender, RoutedEventArgs e)
        {
            ShareFile();
        }

        //工具栏分类变化，打开工具栏
        private void Pivot_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!Settings.IsShowToolBox && isLoaed) { Settings.IsShowToolBox = true; Openboard.Begin(); }
            isLoaed = true;
        }

        //全选
        private void ApbSelectAll_Click(object sender, RoutedEventArgs e)
        {
            if (Gv.Visibility == Visibility.Visible)
            {
                Gv.SelectAll();
            }
            else
            {
                foreach (var item in currentView)
                {
                    dataGrid.SelectedItems.Add(item);
                }
            }


        }

        //反选
        private void ApbUnSelect_Click(object sender, RoutedEventArgs e)
        {
            List<StorageItem> temp = new List<StorageItem>(SelectedItems);
            Gv.SelectAll();
            foreach (var item in currentView)
            {
                dataGrid.SelectedItems.Add(item);
            }
            foreach (var item in temp)
            {
                try
                {
                    Gv.SelectedItems.Remove(item);
                    dataGrid.SelectedItems.Remove(item);
                }
                catch (Exception)
                {
                }
            }
        }

        //复制
        private void ApbCopy_Click(object sender, RoutedEventArgs e)
        {
            List<StorageItem> list = new List<StorageItem>();
            foreach (StorageItem item in SelectedItems)
            {
                list.Add(item);
            }
            CopyFile(list);
        }

        //黏贴
        private async void ApbPaste_Click(object sender, RoutedEventArgs e)
        {
            await PatseFile();
        }

        //剪切
        private void ApbCut_Click(object sender, RoutedEventArgs e)
        {
            CutFile(SelectedItems);
        }

        //重命名
        private async void ApbRename_Click(object sender, RoutedEventArgs e)
        {
            await RenameStorageItem(SelectedItem as StorageItem);
        }

        //删除
        private async void ApbDel_Click(object sender, RoutedEventArgs e)
        {
            List<StorageItem> list = new List<StorageItem>();
            foreach (StorageItem item in SelectedItems)
            {
                list.Add(item);
            }
            await DelFile(list, StorageDeleteOption.Default);
        }

        //永久删除
        private async void ApbForeverDel_Click(object sender, RoutedEventArgs e)
        {
            List<StorageItem> list = new List<StorageItem>();
            foreach (StorageItem item in SelectedItems)
            {
                list.Add(item);
            }

            await DelFile(list, StorageDeleteOption.PermanentDelete);
        }

        //打开文件
        private async void ApbOpen_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                foreach (StorageItem item in SelectedItems)//支持打开多项
                {
                    if (item.IStorageItem is StorageFile storageFile)
                    {
                        await Launcher.LaunchFileAsync(storageFile);
                    }
                    else if (item.IStorageItem is StorageFolder storageFolder)
                    {
                        var uri = new Uri("myexplorer:///sf/" + storageFolder.Path);
                        Launcher.LaunchUriAsync(uri);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        //新建文件夹
        private async void ApbNewFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var newFolder = await (CurrentStorageItem.IStorageItem as StorageFolder).CreateFolderAsync("新建文件夹", CreationCollisionOption.GenerateUniqueName);
                var newone = new StorageItem() { SpecialPath = SpecialPath.ThisPC, DisplayName = newFolder.DisplayName, IStorageItem = newFolder, Path = newFolder.Path };
                Data.currentViewData.Add(newone);
                await RenameStorageItem(newone);
            }
            catch (Exception)
            {
            }

        }

        //全不选
        private void ApbUnSelectAll_Click(object sender, RoutedEventArgs e)
        {
            Gv.SelectedIndex = -1;
            Gv.SelectedItem = null;
            dataGrid.SelectedItem = null;
        }


        private async void ApbPin_Click(object sender, RoutedEventArgs e)
        {

            await RefreshTokenDic();
            if ((SelectedItem).Token != null)
            {

                try
                {
                    List<StorageItem> list = new List<StorageItem>();
                    foreach (StorageItem item in SelectedItems)
                    {
                        list.Add(item);
                    }

                    await UnPinFile(list);
                    ApbPin.Icon = new SymbolIcon(Symbol.Pin);
                }
                catch (Exception)
                {
                }
            }
            else
            {
                try
                {
                    List<StorageItem> list = new List<StorageItem>();
                    foreach (StorageItem item in SelectedItems)
                    {
                        list.Add(item);
                    }

                    await PinFile(list);
                    ApbPin.Icon = new SymbolIcon(Symbol.UnPin);
                }
                catch (Exception)
                {
                }
            }
        }
        #endregion

        //快捷键
        bool isCtrlPressed = false;
        private bool _isTextInClipboard;

        //快捷键
        private async void Gv_KeyDown(object sender, Windows.UI.Xaml.Input.KeyRoutedEventArgs e)
        {


            if (e.Key == VirtualKey.Delete)
            {
                await DelFile(SelectedItems, StorageDeleteOption.Default);
            }
            else if (e.Key == VirtualKey.P && preview.Visibility == Visibility.Collapsed)
            {
                if (SelectedItems.Count == 1)
                {
                    preview.Visibility = Visibility.Visible;
                    preview.StorageItem = SelectedItem;

                }
                else if (dataGrid.SelectedItems.Count == 1)
                {
                    preview.Visibility = Visibility.Visible;
                    preview.StorageItem = SelectedItem;

                }
            }
            else if (e.Key == VirtualKey.Control)
            {
                isCtrlPressed = true;
            }
            else if (e.Key == VirtualKey.C && isCtrlPressed)
            {
                List<StorageItem> list = new List<StorageItem>();
                foreach (StorageItem item in SelectedItems)
                {
                    list.Add(item);
                }
                if (list.Count > 0)
                {
                    CopyFile(list);
                }

            }
            else if (e.Key == VirtualKey.X && isCtrlPressed)
            {
                List<StorageItem> list = new List<StorageItem>();
                foreach (StorageItem item in SelectedItems)
                {
                    list.Add(item);
                }
                if (list.Count > 0)
                {
                    CutFile(SelectedItems);
                }

            }
            else if (e.Key == VirtualKey.V && isCtrlPressed)
            {
                await PatseFile();

            }

        }
        private void Gv_KeyUp(object sender, Windows.UI.Xaml.Input.KeyRoutedEventArgs e)
        {

            if (e.Key == VirtualKey.P && !preview.isLocked)
            {
                preview.Close();

            }
            else if (e.Key == VirtualKey.Control)
            {
                isCtrlPressed = false;
            }
        }

        private void Gv_Tapped(object sender, Windows.UI.Xaml.Input.TappedRoutedEventArgs e)
        {
            Gv.SelectedItem = null;
            dataGrid.SelectedItem = null;
        }

        void ChangeView(ViewMode vm)
        {

            middle.IsChecked = false;
            big.IsChecked = false;
            small.IsChecked = false;
            list.IsChecked = false;
            switch (vm)
            {
                case ViewMode.GVDrvice:
                    Gv.Visibility = Visibility.Visible; dataGrid.Visibility = Visibility.Collapsed; Gv.ItemTemplate = (DataTemplate)Resources["GVDrvice"];
                    break;
                case ViewMode.GVSingle:
                    Gv.Visibility = Visibility.Visible; dataGrid.Visibility = Visibility.Collapsed; Gv.ItemTemplate = (DataTemplate)Resources["GVSingle"]; middle.IsChecked = true;
                    break;
                case ViewMode.GVLarge:
                    Gv.Visibility = Visibility.Visible; dataGrid.Visibility = Visibility.Collapsed; Gv.ItemTemplate = (DataTemplate)Resources["GVLarge"]; big.IsChecked = true;
                    break;
                case ViewMode.GVSmall:
                    Gv.Visibility = Visibility.Visible; dataGrid.Visibility = Visibility.Collapsed; Gv.ItemTemplate = (DataTemplate)Resources["GVSmall"]; small.IsChecked = true;
                    break;
                case ViewMode.DV:
                    Gv.Visibility = Visibility.Collapsed; dataGrid.Visibility = Visibility.Visible; list.IsChecked = true;
                    break;
                default:
                    break;
            }

            if (vm != ViewMode.GVDrvice)
            {
                Settings.CurrentViewMode = vm;
            }
        }

        private void DataGrid_Sorting(object sender, DataGridColumnEventArgs e)
        {
            if (e.Column.SortDirection == null || e.Column.SortDirection == DataGridSortDirection.Descending)
            {
                e.Column.SortDirection = DataGridSortDirection.Ascending;
                //Use the Tag property to pass the bound column name for the sorting implementation 
                if (e.Column.Tag.ToString() == "Name")
                {
                    //Implement ascending sort on the column "Range" using LINQ
                    Data.currentViewData = new ObservableCollection<StorageItem>(from item in Data.currentViewData
                                                                                 orderby item.DisplayName ascending
                                                                                 select item);
                    dataGrid.ItemsSource = Data.currentViewData;

                }
                else if (e.Column.Tag.ToString() == "Size")
                {
                    Data.currentViewData = new ObservableCollection<StorageItem>(from item in Data.currentViewData
                                                                                 orderby item.Size ascending
                                                                                 select item);

                    dataGrid.ItemsSource = Data.currentViewData;
                }
                else if (e.Column.Tag.ToString() == "MDate")
                {
                    Data.currentViewData = new ObservableCollection<StorageItem>(from item in Data.currentViewData
                                                                                 orderby item.MDate ascending
                                                                                 select item);

                    dataGrid.ItemsSource = Data.currentViewData;
                }
                else if (e.Column.Tag.ToString() == "Type")
                {
                    Data.currentViewData = new ObservableCollection<StorageItem>(from item in Data.currentViewData
                                                                                 orderby item.Type ascending
                                                                                 select item);

                    dataGrid.ItemsSource = Data.currentViewData;
                }
            }
            else
            {
                e.Column.SortDirection = DataGridSortDirection.Descending;
                //Use the Tag property to pass the bound column name for the sorting implementation 
                if (e.Column.Tag.ToString() == "Name")
                {
                    //Implement ascending sort on the column "Range" using LINQ
                    Data.currentViewData = new ObservableCollection<StorageItem>(from item in Data.currentViewData
                                                                                 orderby item.DisplayName descending
                                                                                 select item);
                    dataGrid.ItemsSource = Data.currentViewData;

                }
                else if (e.Column.Tag.ToString() == "Size")
                {
                    Data.currentViewData = new ObservableCollection<StorageItem>(from item in Data.currentViewData
                                                                                 orderby item.Size descending
                                                                                 select item);

                    dataGrid.ItemsSource = Data.currentViewData;
                }
                else if (e.Column.Tag.ToString() == "MDate")
                {
                    Data.currentViewData = new ObservableCollection<StorageItem>(from item in Data.currentViewData
                                                                                 orderby item.MDate descending
                                                                                 select item);

                    dataGrid.ItemsSource = Data.currentViewData;
                }
                else if (e.Column.Tag.ToString() == "Type")
                {
                    Data.currentViewData = new ObservableCollection<StorageItem>(from item in Data.currentViewData
                                                                                 orderby item.Type descending
                                                                                 select item);

                    dataGrid.ItemsSource = Data.currentViewData;
                }

            }
        }



        private void StackPanel_ManipulationCompleted_1(object sender, Windows.UI.Xaml.Input.ManipulationCompletedRoutedEventArgs e)
        {
            if (e.Cumulative.Scale > 1.1)
            {
                var st = sender as StackPanel;
                var si = st.Tag as StorageItem;
                preview.Visibility = Visibility.Visible;
                preview.StorageItem = si;
                e.Handled = true;
            }
        }

        private async void AppBarButton_Click_3(object sender, RoutedEventArgs e)
        {
            CoreApplicationView newView = CoreApplication.CreateNewView();
            int newViewId = 0;
            await newView.Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
            {
                Frame frame = new Frame();
                frame.Navigate(typeof(FilesLocker), newView);
                Window.Current.Content = frame;
                // You have to activate the window in order to show it later.
                Window.Current.Activate();
                newViewId = ApplicationView.GetForCurrentView().Id;

            });
            bool viewShown = await ApplicationViewSwitcher.TryShowAsStandaloneAsync(newViewId);

        }

        private void AppInfoButton_Click(object sender, RoutedEventArgs e)
        {
            Info.Visibility = Visibility.Collapsed;
        }

        private StoreContext context = null;

        public void GetRemainingBalance()
        {
            if (Settings.IsVIP)
            {
                ADSe.Visibility = Visibility.Collapsed;
                VIPBT.Visibility = Visibility.Collapsed;
            }
        }

        private async void AppBarButton_Click_4(object sender, RoutedEventArgs e)
        {
            var launcher = Microsoft.Services.Store.Engagement.StoreServicesFeedbackLauncher.GetDefault();
            await launcher.LaunchAsync();
        }

        private void AppBarButton_Click_5(object sender, RoutedEventArgs e)
        {
            About about = new About() { Visibility = Visibility.Collapsed };
            PopViewer.Children.Clear();
            PopViewer.Children.Add(about);
            about.Visibility = Visibility.Visible;
        }

        private void GetVIP(object sender, RoutedEventArgs e)
        {
            Store Store = new Store() { Visibility = Visibility.Collapsed };
            PopViewer.Children.Clear();
            PopViewer.Children.Add(Store);
            Store.Done += GetRemainingBalance;
            Store.Visibility = Visibility.Visible;
            Store.GetAppInfo();

        }
    }
}

