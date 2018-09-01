using System;
using Windows.Storage;
using Windows.UI.Xaml.Controls;

// https://go.microsoft.com/fwlink/?LinkId=234238 上介绍了“内容对话框”项模板

namespace Explorer
{
    public sealed partial class Rename : ContentDialog
    {
        public Rename()
        {
            this.InitializeComponent();
           
        }

        private void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
        }

        public string NewName { get; set; }
        public string OldName { get; set; }

        private void ItemName_TextChanged(object sender, TextChangedEventArgs e)
        {
            string[] s2 = new string[] { "\\", "/", "?", ":", "\"", "|", "*", "<", ">" };
            foreach (var item in s2)
            {
                if (ItemName.Text.Contains(item))
                {
                    IsSecondaryButtonEnabled = false;
                    ItemMes.Text = "文件名不能包含 \\ / ? : \" | * < >";
                    return;
                }
            }
            ItemMes.Text = "";
            NewName = ItemName.Text;
            IsSecondaryButtonEnabled = true;
        }

        private void ContentDialog_Loaded(object sender, Windows.UI.Xaml.RoutedEventArgs e)
        {
            ItemName.Text = OldName;
        }

        private async  void ContentDialog_SecondaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            var s = sender.Tag as IStorageItem;
            try
            {
                await s.RenameAsync((sender as Rename).NewName);
            }
            catch (Exception)
            {

                //   throw;
            }
        }
    }
}
