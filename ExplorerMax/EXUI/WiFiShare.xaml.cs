using Explorer.Helper;
using QRCoder;
using System;
using System.Linq;
using System.Threading.Tasks;
using Windows.Networking.Connectivity;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;

// The User Control item template is documented at https://go.microsoft.com/fwlink/?LinkId=234236

namespace Explorer.EXUI
{
    public sealed partial class WiFiShare : UserControl
    {
        private StorageItem _storageItem;
        public static readonly DependencyProperty StorageItemProperty = DependencyProperty.Register(nameof(StorageItem), typeof(StorageItem), typeof(WiFiShare), new PropertyMetadata(null));
        public StorageItem StorageItem
        {
            get => _storageItem;
            set { _storageItem = value; Load(); }
        }

        public WiFiShare()
        {
            InitializeComponent();
        }
        StorageFile localfile;
        private async void Load()
        {
          
            pr.IsActive = true;
            try
            {
                var rast = await ApplicationData.Current.LocalFolder.GetFolderAsync("RAST");
                await rast.DeleteAsync(StorageDeleteOption.PermanentDelete);
            }
            catch (Exception)
            {
            }
            try
            {
                qr.Source = null;
                ht.Text = "";
                StorageFolder storageFolder = await Windows.ApplicationModel.Package.Current.InstalledLocation.GetFolderAsync("RAST");
                await CopyFile(storageFolder, ApplicationData.Current.LocalFolder);
                var file = StorageItem.IStorageItem as StorageFile;
                var rast = await ApplicationData.Current.LocalFolder.GetFolderAsync("RAST");
                var web = await rast.GetFolderAsync("Web");
                var target = await file.CopyAsync(web, file.Name.Replace(" ","_"), NameCollisionOption.GenerateUniqueName);
                localfile = target;

                HtmlAgilityPack.HtmlDocument htmlDocument = new HtmlAgilityPack.HtmlDocument();
                htmlDocument.Load(web.Path + @"\index.html");
                var a =     htmlDocument.GetElementbyId("HA");
                //var a = htmlDocument.DocumentNode.Element("html").Element("body").Element("a");
                a.Attributes["href"].Value = target.Name;
                a.Attributes["download"].Value = target.Name;

                var h3 = htmlDocument.GetElementbyId("HATEXT");
                //var n = new HtmlAgilityPack.HtmlNode(HtmlAgilityPack.HtmlNodeType.Text, htmlDocument, 0);
                h3.InnerHtml = file.Name;

                var hd = htmlDocument.GetElementbyId("HD");
                //var n = new HtmlAgilityPack.HtmlNode(HtmlAgilityPack.HtmlNodeType.Text, htmlDocument, 0);
                hd.InnerHtml = file.DisplayType;


                var img = await file.GetThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.SingleItem);
                DataReader read = new DataReader(img.GetInputStreamAt(0));
                await read.LoadAsync((uint)img.Size);
                byte[] temp = new byte[img.Size];
                read.ReadBytes(temp);
                var folder = await web.GetFolderAsync("images");
                var f = await folder.CreateFileAsync(file.GetHashCode().ToString() + ".png",CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteBytesAsync(f, temp);


                var im = htmlDocument.GetElementbyId("HI");
                im.Attributes["src"].Value = "images/" + f.Name;

             
                htmlDocument.Save(web.Path + @"\index.html");
                await HTTPShare.InitializeWebServer();

                // 获取本地主机名称列表
                var hosts = NetworkInformation.GetHostNames();
                // 筛选无线或以太网
                var host = hosts.FirstOrDefault(h =>
                {
                    bool isIpaddr = (h.Type == Windows.Networking.HostNameType.Ipv4) || (h.Type == Windows.Networking.HostNameType.Ipv6);
                    // 如果不是IP地址表示的名称，则忽略
                    if (isIpaddr == false)
                    {
                        return false;
                    }
                    IPInformation ipinfo = h.IPInformation;
                    // 71表示无线，6表示以太网
                    if (ipinfo.NetworkAdapter.IanaInterfaceType == 71 || ipinfo.NetworkAdapter.IanaInterfaceType == 6)
                    {
                        return true;
                    }
                    return false;
                });
                if (host != null)
                {
                    if (host.Type == Windows.Networking.HostNameType.Ipv6)
                    {
                        Pa.Text = "http://[" + host.DisplayName + "]:7650";
                        var vit = await GenerateQrCode("http://[" + host.DisplayName + "]:7650");
                        qr.Source = vit;
                    }
                    else
                    {
                        Pa.Text = "http://" + host.DisplayName + ":7650";
                        var vit = await GenerateQrCode("http://" + host.DisplayName + ":7650");
                        qr.Source = vit;
                    }
                }
                else
                {
                    ht.Text = "Err";
                }

            }
            catch (Exception )
            {
                ht.Text = "Err";

            }
            pr.IsActive = false;
        }


        /// <summary>
        /// 生成二维码
        /// </summary>
        /// <param name="text">二维码代表的字符串</param>
        /// <returns></returns>
        public async Task<BitmapImage> GenerateQrCode(string text)
        {
            var img = new BitmapImage();

            var qrGenerator = new QRCodeGenerator();
            var qrData = qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
            var qrCode = new BitmapByteQRCode(qrData);
            var qrImage = qrCode.GetGraphic(20);
            using (var stream = new InMemoryRandomAccessStream())
            {
                using (var writer = new DataWriter(stream.GetOutputStreamAt(0)))
                {
                    writer.WriteBytes(qrImage);
                    await writer.StoreAsync();
                }
                await img.SetSourceAsync(stream);
            }
            return img;
        }

        private async void AppBarButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await localfile.DeleteAsync(StorageDeleteOption.PermanentDelete);
            }
            catch (Exception)
            {

        
            }
        
          
            HTTPShare.Diospe();
        }

        private async static Task CopyFile(IStorageItem s1, StorageFolder s2)
        {

            if (s1 is StorageFile s3)
            {
                await CopyFile(s3, s2);
            }
            else if (s1 is StorageFolder s4)
            {
                await CopyFile(s4, s2);
            }



        }
        private async static Task CopyFile(StorageFolder s1, StorageFolder s2)
        {
            var items = await s1.GetItemsAsync();
            var s3 = await s2.CreateFolderAsync(s1.Name, CreationCollisionOption.OpenIfExists);
            foreach (var item in items)
            {
                if (item is StorageFile file)
                {
                    await CopyFile(file, s3);
                }
                else if (item is StorageFolder folder)
                {
                    await CopyFile(folder, s3);
                }

            }



        }
        private async static Task CopyFile(StorageFile s1, StorageFolder s2)
        {
            await s1.CopyAsync(s2, s1.Name, NameCollisionOption.ReplaceExisting);
        }

        private async void Grid_Tapped(object sender, Windows.UI.Xaml.Input.TappedRoutedEventArgs e)
        {
            try
            {
                await localfile.DeleteAsync(StorageDeleteOption.PermanentDelete);
              
               
                HTTPShare.Diospe();

            }
            catch (Exception)
            {

                throw;
            }
          
        }

      
    }
}
