using Explorer.Helper;
using Microsoft.Toolkit.Uwp.Helpers;
using Microsoft.Toolkit.Uwp.Notifications;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Windows.ApplicationModel.Core;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.UI;
using Windows.UI.Notifications;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

// The Blank Page item template is documented at https://go.microsoft.com/fwlink/?LinkId=234238

namespace Explorer.EXUI
{
    public class HashResult
    {
        public string Mode;
        public string hash;

    }


    /// <summary>
    /// An empty page that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class HashPage : Page
    {
        public HashPage()
        {
            this.InitializeComponent();
            ExtendAcrylicIntoTitleBar();
        }

        private void ExtendAcrylicIntoTitleBar()
        {
            CoreApplication.GetCurrentView().TitleBar.ExtendViewIntoTitleBar = true;
            ApplicationViewTitleBar titleBar = ApplicationView.GetForCurrentView().TitleBar;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        }

        private IStorageItem _sourceStorageItem;


        public IStorageItem SourceStorageItem
        {
            get => _sourceStorageItem;
            set { _sourceStorageItem = value; }
        }
        public CoreApplicationView View;
        private ObservableCollection<HashResult> hashes = new ObservableCollection<HashResult>();
        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            //这个e.Parameter是获取传递过来的参数
            if (e != null)//判断不是null
                
             await GetHash(e);

            Pr.IsActive = false;
        }

        private async System.Threading.Tasks.Task GetHash(NavigationEventArgs e)
        {
            var uri = (FileHashModel)e.Parameter;//获得传送的数据
            SourceStorageItem = uri.Sourec;
            View = uri.ApplicationView;
            List<Hash> ha = uri.HashType;
            List<HashResult> HR = new List<HashResult>();
            await System.Threading.Tasks.Task.Run(async () =>
            {
                foreach (var item in ha)
                {
                    var hash = await HashHelper.GetHash(item, SourceStorageItem as StorageFile);
              
                     HR.Add(new HashResult() { hash = hash, Mode = item.ToString() });
                }
            });
            foreach (var item in HR)
            {
                hashes.Add(item);
            }
         
        }

        private void ListView_ItemClick(object sender, ItemClickEventArgs e)
        {

            DataPackage dataPackage = new DataPackage
            {
                RequestedOperation = DataPackageOperation.Copy
            };

            dataPackage.SetText((e.ClickedItem as HashResult).hash);
            Clipboard.SetContent(dataPackage);
            SentToast((e.ClickedItem as HashResult).hash);
        }

        public void SentToast(string hash)
        {
            ToastContent content = new ToastContent()
            {
                Visual = new ToastVisual()
                {
                    BindingGeneric = new ToastBindingGeneric()
                    {
                        Children =
            {

                new AdaptiveText()
                {
                    Text ="Hash:" +hash+" has been copied to your Clipboard"
                },


            }
                    }
                }
            };

            // Generate the toast notification
            var toast = new ToastNotification(content.GetXml())
            {
                // Assign the tag and group
                Tag = hash,
                Group = "Hash",
                // Assign initial NotificationData values
                // Values must be of type string
                Data = new NotificationData()
            };

            // Provide sequence number to prevent out-of-order updates, or assign 0 to indicate "always update"
            toast.Data.SequenceNumber = 1;

            // Show the toast notification to the user
            ToastNotificationManager.CreateToastNotifier().Show(toast);
        }
    }
}
