using Explorer.Helps;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using Windows.ApplicationModel.Core;
using Windows.ApplicationModel.Resources;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI;
using Windows.UI.Popups;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

//https://go.microsoft.com/fwlink/?LinkId=234236 上介绍了“用户控件”项模板

namespace Explorer
{
    public sealed partial class AddMyLockFile : UserControl, INotifyPropertyChanged
    {
        #region 用于数据绑定更新
        public event PropertyChangedEventHandler PropertyChanged = delegate { };

        public void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            this.PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion

        public AddMyLockFile()
        {
            this.InitializeComponent();

        }


        public CoreApplicationView cv;


        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {



        }
        StorageFile file;
        int Keysize = 128;

        DispatcherTimer fileWatch = new DispatcherTimer();
        private byte[] KeyG(string pass)
        {


            if (pass != "")
            {
                byte[] bb = Encoding.UTF8.GetBytes(pass);
                byte[] key = new byte[Keysize / 8];
                key[0] = (byte)bb.Length;

                int j = 0;
                while (j < bb.Length)
                {
                    for (int i = 1; i < key.Length; i++)
                    {
                        if (j < bb.Length)
                        {
                            key[i] += bb[j];
                            j++;
                        }
                        else
                        {

                        }

                    }
                }
                return key;
            }
            return null;
        }
        SmLock sm = new SmLock();
        private async void Button_Click(object sender, RoutedEventArgs e)
        {


            if (file != null)
            {
                Aes aes = Aes.Create();
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.ISO10126;
                aes.KeySize = Keysize;
                try
                {
                    aes.Key = KeyG(Password.Text);
                    aes.IV = new byte[aes.BlockSize / 8];
                }
                catch (Exception)
                {

                    return;
                }



                configPanel.Visibility = Visibility.Collapsed;

                ProgressPanel.Visibility = Visibility.Visible;
                var v = await file.GetScaledImageAsThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.ListView);
                sm.cv = cv;
                await sm.Encrypt(file, ApplicationData.Current.LocalFolder.Path + "\\Locker\\" + file.Name + ".maxlock", aes);

                Changed();
                MessageDialog messageDialog = new MessageDialog(ResourceLoader.GetForCurrentView("Resources").GetString("DElORFIle"), ResourceLoader.GetForCurrentView("Resources").GetString("Tip"));
                messageDialog.Commands.Add(new UICommand(ResourceLoader.GetForCurrentView("Resources").GetString("Del"), async (a) =>
                {
                    await file.DeleteAsync(StorageDeleteOption.PermanentDelete);

                }));
                messageDialog.Commands.Add(new UICommand(ResourceLoader.GetForCurrentView("Resources").GetString("cancel"), (a) =>
                {
                }));
                await  messageDialog.ShowAsync();
            }

        }



        private async void Button_Click_1(object sender, RoutedEventArgs e)
        {
            FileOpenPicker fileOpen = new FileOpenPicker();
            fileOpen.ViewMode = PickerViewMode.List;
            string[] st = new string[] { "jpg" ,"iso","wim","png","txt","doc","docx","xls","xlsx","ppt","pptx","zip","rar","7z","tar","html","js","cs", "c", "cpp", "xaml",
                                                    "pfx" ,"exe","esd","pdf","dwg","bmp","gif","ico","mp4","avi","mkv","wav","obj","wmv","tif","ts","py","3mf", "mp3", "flag", "more"

            };
            foreach (var item in st)
            {
                fileOpen.FileTypeFilter.Add("." + item);
            }


            file = await fileOpen.PickSingleFileAsync();
            if (file != null)
            {
                FileNameTB.Text = file.Name;
            }
            else
            {
                XLock.IsEnabled = false;
            }
      
        }


        public delegate void RefreshHandler();
        public event RefreshHandler Changed;
      

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            PasswordBox tb = sender as PasswordBox;
            if (Password.Text == tb.Password) { tb.BorderBrush = new SolidColorBrush(Colors.Green); XLock.IsEnabled = true; } else { tb.BorderBrush = new SolidColorBrush(Colors.Red); }
        }
    }
}
