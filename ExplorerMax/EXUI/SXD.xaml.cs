using System;
using System.Collections.Generic;
using Windows.Storage;
using Windows.UI.Xaml.Controls;

// https://go.microsoft.com/fwlink/?LinkId=234238 上介绍了“内容对话框”项模板

namespace Explorer
{
    public sealed partial class SXD : ContentDialog
    {
        private readonly StorageItem File;
        string type;
        ulong Size;
        DateTimeOffset ModifiedTime;
        public SXD(StorageItem i)
        {
            try
            {
                File = i;
                Ini();
            }
            catch (Exception)
            {
            }
            this.InitializeComponent();
            pop.ExitProgress = new EXUI.PopDig.act(() => {
                

            });
        }
        async void Ini()
        {
            var Properties = await File.IStorageItem.GetBasicPropertiesAsync();
            List<string> li = new List<string>()
            {
                "System.ApplicationName",
                "System.FileExtension"
            };
            if (File.IStorageItem is StorageFile sf)
            {
                type = sf.ContentType;

                Size = Properties.Size;
                ModifiedTime = Properties.DateModified;
                var ans = await sf.Properties.RetrievePropertiesAsync(li);

            }
            else if (File.IStorageItem is StorageFolder sf2)
            {

            }


        }
        private async void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            try
            {
                await File.IStorageItem.RenameAsync(FileName.Text, NameCollisionOption.FailIfExists);
            }
            catch (Exception)
            {
            }
        }

        private void ContentDialog_SecondaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
        }

        private bool isNameChange = false;
        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            isNameChange = true;
        }
    }
}
