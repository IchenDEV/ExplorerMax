using Explorer.Helps;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

//https://go.microsoft.com/fwlink/?LinkId=234236 上介绍了“用户控件”项模板

namespace Explorer
{
    public sealed partial class UnLock : UserControl
    {
        StorageFile file;
        StorageFile fileS;
        public UnLock(StorageFile sf)
        {

            file = sf;
            this.InitializeComponent();
        }

        private readonly int Keysize = 128;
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
    public     SmLock smLock = new SmLock();
        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            Aes aes = Aes.Create();
            if (Pass.Text != null)
            {
                aes.KeySize = Keysize;
                aes.Key = KeyG(Pass.Text);
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.ISO10126;

                aes.IV = new byte[aes.BlockSize / 8];
                config.Visibility = Visibility.Collapsed;
                ProgressPanel.Visibility = Visibility.Visible;

                if (await smLock.Decrypt(file, fileS, aes))
                {
                    Done();
                }
                else
                {
                    pr.Foreground = new Windows.UI.Xaml.Media.SolidColorBrush(Colors.Red);
                    tbs.Text = "Err";
                }
            }

        }

        private async void Button_Click_1(object sender, RoutedEventArgs e)
        {
            FileSavePicker savePicker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary
            };
            // Dropdown of file types the user can save the file as

            var ss = file.Name.Split(".");

            savePicker.FileTypeChoices.Add("file", new List<string>() { "." + ss[ss.Length - 2] });
            // Default file name if the user does not type one in or select a file to replace
            savePicker.SuggestedFileName = file.Name.Replace(".maxlock", "");

            fileS = await savePicker.PickSaveFileAsync();
            if (file != null)
            {

                save.Text = fileS.Path;
                ulBT.IsEnabled = true;
            }
            else
            {
                ulBT.IsEnabled = false;
            }
      
        }

        public delegate void DoneHandler();
        public event DoneHandler Done;
    }
}
