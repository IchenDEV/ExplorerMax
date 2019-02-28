using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Windows.ApplicationModel.Core;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI;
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
    public sealed partial class FilesLocker : Page
    {
        public FilesLocker()
        {
            this.InitializeComponent();
            ExtendAcrylicIntoTitleBar();
        }

        private readonly ObservableCollection<StorageFile> Files = new ObservableCollection<StorageFile>();
        CoreApplicationView cv;
        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            DataTransferManager dataTransferManager = DataTransferManager.GetForCurrentView();
            dataTransferManager.DataRequested += DataTransferManager_DataRequested;
            base.OnNavigatedTo(e);
            cv = (CoreApplicationView)e.Parameter;

        }

        private void ExtendAcrylicIntoTitleBar()
        {
            CoreApplication.GetCurrentView().TitleBar.ExtendViewIntoTitleBar = true;
            ApplicationViewTitleBar titleBar = ApplicationView.GetForCurrentView().TitleBar;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        }
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            Refresh();
        }

        private async void Refresh()
        {
            StorageFolder LockerFolder = (await ApplicationData.Current.LocalFolder.CreateFolderAsync("Locker", CreationCollisionOption.OpenIfExists));
            var files = new ObservableCollection<StorageFile>(await LockerFolder.GetFilesAsync());
            foreach (var item in files)
            {
                int i = 0;
                for (; i < Files.Count; i++)
                {
                    if (item.Name == Files[i].Name)
                    {
                        break;
                    }
                }


                if (i >= Files.Count)
                {
                    Files.Add(item);
                }
            }

            for (int j = 0; j < Files.Count; j++)
            {
                int i = 0;
                for (; i < files.Count; i++)
                {
                    if (Files[j].Name == files[i].Name)
                    {
                        break;
                    }
                }
                if (i >= files.Count)
                {
                    Files.RemoveAt(j);
                }
            }
        }

        private void MyLockFileChanged()
        {

            DPanel.Visibility = Visibility.Collapsed;
            try
            {
                DPanel.Children.RemoveAt(1);
            }
            catch (Exception)
            {

            }
            Refresh();
            Refresh();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            if (DPanel.Visibility != Visibility.Visible)
            {
                DPanel.Visibility = Visibility.Visible;
                AddMyLockFile addMyLock = new AddMyLockFile() { cv = cv };

                addMyLock.Changed += MyLockFileChanged;
                DPanel.Children.Add(addMyLock);
                Refresh();
            }

            //< local:AddMyLockFile Changed = "AddMyLockFile_Changed" />
        }

        private void AppBarButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                DPanel.Children.RemoveAt(1);
            }
            catch (Exception)
            {

            }

            DPanel.Visibility = Visibility.Collapsed;
        }

        private async void AppBarButton_Click_1(object sender, RoutedEventArgs e)
        {
            Button s = sender as Button;
            string name = s.Tag as String;
            try
            {
                var f = await StorageFile.GetFileFromPathAsync(ApplicationData.Current.LocalFolder.Path + "\\Locker\\" + name);
                await f.DeleteAsync(StorageDeleteOption.PermanentDelete);
            }
            catch (Exception)
            {


            }

            Refresh();
        }

        private async void AppBarButton_Click_2(object sender, RoutedEventArgs e)
        {
            Button s = sender as Button;
            string name = s.Tag as String;
            if (DPanel.Children.Count == 1)
            {
                var f = await StorageFile.GetFileFromPathAsync(ApplicationData.Current.LocalFolder.Path + "\\Locker\\" + name);

                UnLock un = new UnLock(f);
                un.smLock.cv = cv;
                DPanel.Children.Add(un); DPanel.Visibility = Visibility.Visible;
                un.Done += MyLockFileChanged;
            }

        }

        private void ReButton_Click(object sender, RoutedEventArgs e)
        {
            Refresh();
        }

        private async void AppBarButton_Click_0(object sender, RoutedEventArgs e)
        {
            Button s = sender as Button;
            string name = s.Tag as String;

            var f = await StorageFile.GetFileFromPathAsync(ApplicationData.Current.LocalFolder.Path + "\\Locker\\" + name);

            item = f;
            DataTransferManager.ShowShareUI();
        }
        StorageFile item;

        private void DataTransferManager_DataRequested(DataTransferManager sender, DataRequestedEventArgs args)
        {
            DataRequest request = args.Request;
            List<IStorageItem> list = new List<IStorageItem>
            {

                //遍历选中项，添加到剪贴板

                item
            };

            request.Data.Properties.Title = "Share";

            request.Data.Properties.Description = item.DisplayName + " ...";

            request.Data.SetStorageItems(list);
        }

        private async void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            FileOpenPicker fileOpen = new FileOpenPicker
            {
                ViewMode = PickerViewMode.List
            };
            string[] st = new string[] { "maxlock"

            };
            foreach (var item in st)
            {
                fileOpen.FileTypeFilter.Add("." + item);
            }


            var file = await fileOpen.PickSingleFileAsync();
            if (file != null)
            {
                PR.IsActive = true;
                await file.CopyAsync((await ApplicationData.Current.LocalFolder.GetFolderAsync("Locker")), file.Name, NameCollisionOption.GenerateUniqueName);
                Refresh();
                PR.IsActive = false;
            }
        }

        private async void AppBarButton_Click_4(object sender, RoutedEventArgs e)
        {
            Button s = sender as Button;
            string name = s.Tag as String;
            var sp = name.Split('.',StringSplitOptions.RemoveEmptyEntries);
            var ext = sp[sp.Length - 2];
            var f = await StorageFile.GetFileFromPathAsync(ApplicationData.Current.LocalFolder.Path + "\\Locker\\" + name);
            FileSavePicker savePicker = new FileSavePicker
            {
                DefaultFileExtension = ".maxlock"
            };
            savePicker.FileTypeChoices.Add("File", new List<string>() { ".maxlock" });
            savePicker.SuggestedFileName = name.Replace(".maxlock", "");
            var sf = await savePicker.PickSaveFileAsync();
            if (sf != null)
            {
                PR.IsActive = true;
                await f.CopyAndReplaceAsync(sf);
                PR.IsActive = false;
            } 
        }
    }
}
