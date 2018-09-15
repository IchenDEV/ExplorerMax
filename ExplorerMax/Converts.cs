using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Windows.ApplicationModel.Resources;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Media.Imaging;

namespace Explorer
{
    /// <summary>
    /// 页面值转换器
    /// </summary>

    public class SingleLogoConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, string language)
        {
            uint size = System.Convert.ToUInt32(System.Convert.ToUInt32(parameter as string));

            BitmapImage bitmap = new BitmapImage();
         
            try
            {
                Method(value, bitmap, size);
            }
            catch (Exception)
            {
                bitmap = new BitmapImage(new Uri("appx:///Assets/File.png"));
            }

            return bitmap;

        }

        private static async void Method(object value, BitmapImage bitmap, UInt32 size)
        {

            try
            {
                var file = value as StorageItem;
                if (file.IStorageItem is StorageFolder f2)
                {
             await       bitmap.SetSourceAsync(await (await StorageFile.GetFileFromApplicationUriAsync(new Uri("ms-appx:///Assets/Folder.png"))).OpenAsync(FileAccessMode.Read));
                    if (await f2.GetParentAsync() == null)
                    {
                        var temp = await f2.GetThumbnailAsync(ThumbnailMode.SingleItem, size, ThumbnailOptions.UseCurrentScale);

                        await bitmap.SetSourceAsync(temp);
                    }
                    else
                    {

                        var temp = await f2.GetThumbnailAsync(ThumbnailMode.SingleItem, size, ThumbnailOptions.UseCurrentScale);

                        await bitmap.SetSourceAsync(temp);
                    }


                }
                else if (file.IStorageItem is StorageFile f3)
                {
                    await bitmap.SetSourceAsync(await (await StorageFile.GetFileFromApplicationUriAsync(new Uri("ms-appx:///Assets/File.png"))).OpenAsync(FileAccessMode.Read));
                    var temp = await f3.GetThumbnailAsync(ThumbnailMode.SingleItem, 64, ThumbnailOptions.UseCurrentScale);

                    await bitmap.SetSourceAsync(temp);
                }

            }
            catch (Exception)
            {


            }


        }



        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }

    /// <summary>
    /// 列表从StorageItem 到图标
    /// </summary>
    public class ListLogoConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, string language)
        {
            BitmapImage bitmap = new BitmapImage();
            try
            {
                NewMethod(value, bitmap);
            }
            catch (Exception)
            {

                bitmap = new BitmapImage();
            }
            return bitmap;
        }

        private static async void NewMethod(object value, BitmapImage bitmap)
        {
            try
            {
                if (value is StorageItem file)
                {

                    if (file.IStorageItem is StorageFolder f2)
                    {
                        try
                        {
                            var a = await f2.GetParentAsync();

                            var temp = await f2.GetThumbnailAsync(ThumbnailMode.SingleItem, 32, ThumbnailOptions.UseCurrentScale);
                            bitmap.SetSource(temp);

                        }
                        catch (Exception)
                        {

                            bitmap.UriSource = new Uri("ms-appx:///Assets/FolderImg.png");
                        }

                    }
                    else if (file.IStorageItem is StorageFile f3)
                    {
                        var temp = await f3.GetThumbnailAsync(ThumbnailMode.SingleItem, 32, ThumbnailOptions.UseCurrentScale);
                        bitmap.SetSource(temp);
                    }
                    else
                    {
                        switch (file.SpecialPath)
                        {
                            case SpecialPath.Quick:
                                bitmap.UriSource = new Uri("ms-appx:///Assets/quick.png");
                                break;
                            case SpecialPath.ThisPCRoot:
                                bitmap.UriSource = new Uri("ms-appx:///Assets/ThisPC.png");
                                break;
                        }
                    }
                }
            }
            catch (Exception)
            {
                bitmap.UriSource = new Uri("ms-appx:///Assets/FolderImg.png");
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }

    public class BackNextConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, string language)
        {
            var c = value as ObservableCollection<StorageFolder>;
            if (c.Count > 0)
            {
                return true;
            }
            return false;
        }



        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }

    /// <summary>
    /// 文件名转换
    /// </summary>
    public class FileNameConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, string language)
        {
            var file = value as StorageItem;
            string name = "", name2 = "";
            if (file.IStorageItem is StorageFolder f2)
            {
                name = f2.DisplayName;
                name2 = f2.DisplayName;
            }
            else if (file.IStorageItem is StorageFile f3)
            {
                name = f3.DisplayName;
                name2 = f3.Name;
            }

            if (!Settings.IsShowExtName)
            {
                return name;
            }
            else
            {
                return name2;
            }
        }
        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }

    /// <summary>
    /// 文件大小转换
    /// </summary>
    public class FileSizeConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, string language)
        {
            try
            {
                double allSize = System.Convert.ToDouble(value);
                string ans = "";
                if (allSize > 0)
                {
                    int i = 0;
                    for (; allSize > 1024; i++)
                    {
                        allSize /= 1024;
                    }
                    ans += "\t " + allSize.ToString("F2") + ((DataSize)i).ToString();
                }
                return ans;
            }
            catch (Exception)
            {

                return "";
            }

        }
        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }


    public class SizePerConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is Disk disk)
            {
                return (double)(disk.Capacity - disk.FreeSpace) * 100 / disk.Capacity;
            }
            else
            {
                return "";
            }

        }
        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }

    public class DiskSizeStringConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, string language)
        {


            if (value is Disk disk)
            {

                double allSize = System.Convert.ToDouble(disk.Capacity);
                string ans = "";
                if (allSize > 0)
                {
                    int i = 0;
                    for (; allSize > 1024; i++)
                    {
                        allSize /= 1024;
                    }
                    ans += "\t " + allSize.ToString("F2") + ((DataSize)i).ToString();
                }

                double FreeSize = System.Convert.ToDouble(disk.FreeSpace);
                string ans2 = "";
                if (FreeSize > 0)
                {
                    int i = 0;
                    for (; FreeSize > 1024; i++)
                    {
                        FreeSize /= 1024;
                    }
                    ans2 += "\t " + FreeSize.ToString("F1") + ((DataSize)i).ToString();
                }
            
                return String.Format(ResourceLoader.GetForCurrentView("Resources").GetString("DiskSizeString"), ans2.Trim(), ans.Trim());
            }
            else
            {
                return "";
            }

        }
        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }

    public class HashEnableConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, string language)
        {

         var so =  value as StorageItem;
            if (so.IStorageItem is  StorageFile)
            {

                return Visibility.Visible;
            }
            else
            {
                return Visibility.Collapsed;
            }

        }
        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }

    public class TrueEnableConverter : IValueConverter
    {

        public object Convert(object value, Type targetType, object parameter, string language)
        {

  
            if (((bool)value))
            {

                return Visibility.Visible;
            }
            else
            {
                return Visibility.Collapsed;
            }

        }
        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }


    public class LockerSize : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            BasicProperties vp = Task.Run<BasicProperties>(async () =>
            {
                var vs = await StorageFile.GetFileFromPathAsync(value.ToString());
                return await vs.GetBasicPropertiesAsync();


            }).Result;


            ulong size = vp.Size;
            int times = 0;
            string ans = "";
            while (size > 1024)
            {
                times++;
                size /= 1024;
            }

            switch (times)
            {
                case 0:
                    ans = size + "B";
                    break;
                case 1:
                    ans = size + "KB";
                    break;
                case 2:
                    ans = size + "MB";
                    break;
                case 3:
                    ans = size + "GB";
                    break;
                case 4:
                    ans = size + "TB";
                    break;
            }

            return ans;

        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }
    public class LockerLogo : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {

            BitmapImage bitmap;
            var e = value.ToString().ToUpper().Split(".");
            var eName = e[e.Length - 2];
            try
            {
                bitmap = new BitmapImage(new Uri("ms-appx:///Assets/FilesLocker/FileT/" + eName + ".png"));
            }
            catch (Exception)
            {

                bitmap = new BitmapImage();
            }

            return bitmap;

        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            return true;
        }
    }
}
