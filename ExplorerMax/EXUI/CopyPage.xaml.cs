using System;
using Windows.ApplicationModel.Core;
using Windows.Storage;
using Windows.UI;
using Windows.UI.Popups;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

// https://go.microsoft.com/fwlink/?LinkId=234238 上介绍了“空白页”项模板

namespace Explorer
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class CopyPage : Page
    {

       

        private void ExtendAcrylicIntoTitleBar()
        {
            CoreApplication.GetCurrentView().TitleBar.ExtendViewIntoTitleBar = true;
            ApplicationViewTitleBar titleBar = ApplicationView.GetForCurrentView().TitleBar;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        }

        private IStorageItem _sourceStorageItem;
        public static readonly DependencyProperty SourceStorageItemProperty = DependencyProperty.Register(nameof(SourceStorageItem), typeof(IStorageItem), typeof(CopyPage), new PropertyMetadata(null));

        public IStorageItem SourceStorageItem
        {
            get => _sourceStorageItem;
            set { _sourceStorageItem = value; }
        }
        public CoreApplicationView View;
        private StorageFolder _destStorageItem;
        public static readonly DependencyProperty destStorageItemProperty = DependencyProperty.Register(nameof(DestStorageItem), typeof(StorageFolder), typeof(CopyPage), new PropertyMetadata(null));

        public StorageFolder DestStorageItem
        {
            get => _destStorageItem;
            set { _destStorageItem = value; }
        }

        public CopyPage()
        {

            this.InitializeComponent();
            ExtendAcrylicIntoTitleBar();
            Pol.Points.Add(new Windows.Foundation.Point(0, 0));
            Pol.Points.Add(new Windows.Foundation.Point(0, 0));
            timer.Interval = new System.TimeSpan(0, 0, 1);
            timer.Tick += Timer_Tick;
      
           
        }

        ulong lastData = 0;

        private void Timer_Tick(object sender, object e)
        {
            //计算文件复制速度
            fileCopy.CurrentSpeed = fileCopy.FinishFileSize - lastData;
            lastData = fileCopy.FinishFileSize;

            //画图
            var p = Pol.Points[Pol.Points.Count - 1];
            Pol.Points.Remove(p);
            Pol.Points.Add(new Windows.Foundation.Point(fileCopy.CurrentProgress * polGrid.ActualWidth / 100, fileCopy.CurrentSpeed / 1024 / 1024));
            Pol.Points.Add(new Windows.Foundation.Point(fileCopy.CurrentProgress * polGrid.ActualWidth / 100, 0));
            //PolCT.TranslateX = fileCopy.CurrentProgress / 100;

        }

        FileCopy fileCopy;

        DispatcherTimer timer = new DispatcherTimer();

        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            //这个e.Parameter是获取传递过来的参数
            if (e != null)//判断不是null
            {
                var uri = (FileCopyModel)e.Parameter;//获得传送的数据
                SourceStorageItem = uri.Sourec;
                DestStorageItem = uri.Dest;
                View = uri.ApplicationView;
                fileCopy = new FileCopy(SourceStorageItem, DestStorageItem);
               
                fileCopy.Finished += FileCopy_Finished;
                try
                {
                    timer.Start();
                    await fileCopy.Copy();
                }
                catch (System.Exception ex)
                {
                    MessageDialog messageDialog = new MessageDialog(ex.Message);
                 await   messageDialog.ShowAsync();

                }
            }
        }

        /// <summary>
        /// 完成，关闭
        /// </summary>
        private void FileCopy_Finished()
        {
            timer.Stop();
            View.CoreWindow.Close();       
        }

        //取消
        private void AppBarButton_Click(object sender, RoutedEventArgs e)
        {
            fileCopy.Cancel();
            View.CoreWindow.Close();
        }

        //暂停
        private async void AppBarButton_Click_1(object sender, RoutedEventArgs e)
        {
            if (fileCopy.CurrentCopyStatus == FileCopy.CopyStatus.Copying)
            {
                Pab.Icon = new SymbolIcon(Symbol.Redo);
                fileCopy.Pause();

            }
            else if (fileCopy.CurrentCopyStatus == FileCopy.CopyStatus.paused)
            {
                Pab.Icon = new SymbolIcon(Symbol.Pause);
                await fileCopy.Resume();

            }
        }

        /// <summary>
        /// 固定窗口大小
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
           
            if (View.CoreWindow.Bounds.Width == 800 && Window.Current.Bounds.Height == 400)
            {
            }
            else
            {
                View.CoreWindow.Activate();
                ApplicationView.GetForCurrentView().TryResizeView(new Windows.Foundation.Size(800, 400));
            }

        }
    }
}
