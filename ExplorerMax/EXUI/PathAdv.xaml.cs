using Microsoft.Toolkit.Uwp.Helpers;
using System;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.Resources;
using Windows.Storage;
using Windows.System;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;

namespace Explorer
{

    public sealed partial class PathAdv : UserControl
    {

        private StorageItem _storageItem;
        public static readonly DependencyProperty StorageItemProperty = DependencyProperty.Register(nameof(StorageItem), typeof(StorageItem), typeof(PathAdv), new PropertyMetadata(null));

        public StorageItem StorageItem
        {
            get => _storageItem;
            set { _storageItem = value; SetSpecialPath(value.SpecialPath); OnPathChanged(); }
        }
        SpecialPath CurrentSpecialPath = SpecialPath.ThisPC;
        private void SetSpecialPath(SpecialPath sp)
        {
            CurrentSpecialPath = sp;
            switch (sp)
            {
                case SpecialPath.ThisPCRoot:
                    rootPath.Content = ResourceLoader.GetForCurrentView("Resources").GetString("thisPC");
                    St.Children.Clear();
                    break;
                case SpecialPath.Quick:
                    rootPath.Content = ResourceLoader.GetForCurrentView("Resources").GetString("QuickAccess");
                    St.Children.Clear();
                    break;
                case SpecialPath.Picture:
                    rootPath.Content = ResourceLoader.GetForCurrentView("Resources").GetString("PictureL");
                    break;
                case SpecialPath.Video:
                    rootPath.Content = ResourceLoader.GetForCurrentView("Resources").GetString("VideoL");
                    break;
                case SpecialPath.Music:
                    rootPath.Content = ResourceLoader.GetForCurrentView("Resources").GetString("MusicL");
                    break;
                case SpecialPath.ThisPC:
                    rootPath.Content = ResourceLoader.GetForCurrentView("Resources").GetString("thisPC");
                    break;

            }
        }

        public PathAdv()
        {
            this.InitializeComponent();

        }

        public async void OnPathChanged()
        {
            pathTB.Visibility = Visibility.Collapsed;

            if (StorageItem != null)
            {
                try
                {
                    string STPath = StorageItem.IStorageItem.Path;
                    StorageItem.Path = StorageItem.IStorageItem.Path;
                    pathTB.Text = STPath;
                    var pathSplit = STPath.Split(new char[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
                    St.Children.Clear();
                    foreach (var item in pathSplit)
                    {
                        StackPanel s = new StackPanel
                        {
                            VerticalAlignment = VerticalAlignment.Stretch,
                            Orientation = Orientation.Horizontal
                        };
                        Button button = new Button
                        {
                            Style = Resources["ButtonRevealStyle"] as Style,
                            Background = new SolidColorBrush(Colors.Transparent),
                            Content = item,
                            Tag = item,
                            VerticalAlignment = VerticalAlignment.Stretch
                        };
                        var menu = new MenuFlyout
                        {
                            MenuFlyoutPresenterStyle = Resources["MenuFlyoutPresenter"] as Style
                        };
                        button.Click += Button_Click;

                        menu.Items.Clear();
                        var path0 = item;
                        if (StorageItem != null)
                        {
                            int point = StorageItem.IStorageItem.Path.IndexOf(path0) + path0.Length;
                            string myPath = "";
                            if (StorageItem.Path.Length > point)
                            {
                                myPath = StorageItem.Path.Remove(point);
                            }
                            else
                            {
                                myPath = StorageItem.Path;
                            }
                            await DispatcherHelper.ExecuteOnUIThreadAsync(async () =>
                            {
                                var SF = await StorageFolder.GetFolderFromPathAsync(myPath);
                                var newFolderlist = await SF.GetFoldersAsync();
                                foreach (var item2 in newFolderlist)
                                {
                                    var x = new StorageItem() { IStorageItem = item2, SpecialPath = CurrentSpecialPath, Path = item2.Path, DisplayName = item2.DisplayName };
                                    var MFI = new MenuFlyoutItem() { Text = item2.DisplayName, Tag = x };
                                    MFI.Click += MFI_Click;
                                    menu.Items.Add(MFI);
                                }
                            });
                        }

                        button.ContextFlyout = menu;
                        s.Children.Add(button);
                        St.Children.Add(s);
                    }
                }
                catch
                {
                }
            }
            else
            {
            }
        }


        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            pathTB.Visibility = Visibility.Collapsed;
            var path0 = (sender as Button).Tag as string;
            int point = StorageItem.Path.IndexOf(path0) + path0.Length;
            if (StorageItem.Path.Length > point)
            {
                var myPath = StorageItem.Path.Remove(point);
                var SF = await StorageFolder.GetFolderFromPathAsync(myPath);
                StorageItem = new StorageItem() { IStorageItem = SF, SpecialPath = CurrentSpecialPath, Path = SF.Path, DisplayName = SF.DisplayName };
                PathChanged();
            }
            pathTB.Visibility = Visibility.Collapsed;
        }


        public delegate void PathChangedHandler();
        public event PathChangedHandler PathChanged;

        private void MFI_Click(object sender, RoutedEventArgs e)
        {
            St.Children.Clear();
            StorageItem = (StorageItem)((MenuFlyoutItem)sender).Tag;
            PathChanged();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            pathTB.Visibility = Visibility.Collapsed;
            St.Children.Clear();
            StorageItem.Path = "";
            StorageItem.DisplayName = rootPath.Content.ToString();

            if (StorageItem.SpecialPath == SpecialPath.ThisPC)
            {
                StorageItem.SpecialPath = SpecialPath.ThisPCRoot;
            }
            StorageItem.IStorageItem = null;
            PathChanged();
            pathTB.Visibility = Visibility.Collapsed;
            pathTB.Visibility = Visibility.Collapsed;
            pathTB.Visibility = Visibility.Collapsed;
        }

        private void UserControl_Tapped(object sender, Windows.UI.Xaml.Input.TappedRoutedEventArgs e)
        {
            pathTB.Focus(FocusState.Programmatic);
            pathTB.Visibility = Visibility.Visible;

        }

        private async void PathTB_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            try
            {
                var CurrentStorageItem = await StorageFile.GetFileFromPathAsync(args.QueryText);
                if (!await Launcher.LaunchFileAsync(CurrentStorageItem))
                {
                    ///启动Win32 加载  
                }
            }
            catch
            {
                try
                {
                    var CurrentStorageItem = await StorageFolder.GetFolderFromPathAsync(args.QueryText);

                    StorageItem = new StorageItem() { DisplayName = CurrentStorageItem.DisplayName, IStorageItem = CurrentStorageItem, Path = CurrentStorageItem.Path, SpecialPath = SpecialPath.ThisPC };
                    PathChanged();
                }
                catch (Exception)
                {
                }
            }
            sender.Visibility = Visibility.Collapsed;
        }


        private void PathTB_LostFocus(object sender, RoutedEventArgs e)
        {

            pathTB.Visibility = Visibility.Collapsed;
        }

        private void StackPanel_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
        {
            pathTB.Focus(FocusState.Programmatic);
            pathTB.Visibility = Visibility.Visible;
        }

        private void MenuFlyoutItem_Click(object sender, RoutedEventArgs e)
        {
            DataPackage dataPackage = new DataPackage
            {
                RequestedOperation = DataPackageOperation.Copy
            };
            dataPackage.SetText(StorageItem.Path);
            Clipboard.SetContent(dataPackage);
        }

        private void MenuFlyoutItem_Click_1(object sender, RoutedEventArgs e)
        {
            pathTB.Focus(FocusState.Programmatic);
            pathTB.Visibility = Visibility.Visible;
        }
    }
}
