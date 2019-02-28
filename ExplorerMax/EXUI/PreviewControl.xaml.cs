using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Explorer.Helper;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Data.Pdf;
using Windows.Media.Core;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;

namespace Explorer
{
    public sealed partial class PreviewControl : UserControl
    {

        private StorageItem _storageItem;
        public static readonly DependencyProperty StorageFolderProperty = DependencyProperty.Register(nameof(StorageItem), typeof(StorageItem), typeof(PathAdv), new PropertyMetadata(null));
        public bool isLocked = false;
        public StorageItem StorageItem
        {
            get => _storageItem;
            set { _storageItem = value;sb.Begin(); LoadFile(); }
        }

        public PreviewControl()
        {
            this.InitializeComponent();
        }
        /// <summary>
        /// 加载文件
        /// </summary>
        public async void LoadFile()
        {
            items.Children.Clear();
            GV.Children.Clear();
            NameTb.Text = StorageItem.DisplayName;
            try
            {
                if (StorageItem.IStorageItem is StorageFile sf)
                {
                    switch (sf.FileType.ToLower())
                    {
                        case ".pdf":
                            await LoadPDF(sf);
                            break;
                        case ".png":
                            ImageLoad();
                            break;
                        case ".bmp":
                            ImageLoad();
                            break;
                        case ".heic":
                            ImageLoad();
                            break;
                        case ".jpg":
                            ImageLoad();
                            break;
                        case ".jpeg":
                            ImageLoad();
                            break;
                        case ".jpe":
                            ImageLoad();
                            break;
                        case ".gif":
                            ImageLoad();
                            break;
                        case ".ico":
                            ImageLoad();
                            break;
                        case ".txt":
                            await TextLoad();
                            break;
                        case ".log":
                            await TextLoad();
                            break;
                        case ".xml":
                            await TextLoad();
                            break;
                        case ".cs":
                            await TextLoad();
                            break;
                        case ".c":
                            await TextLoad();
                            break;
                        case ".xaml":
                            await TextLoad();
                            break;
                        case ".cpp":
                            await TextLoad();
                            break;
                        case ".sin":
                            await TextLoad();
                            break;
                        case ".psd1":
                            await TextLoad();
                            break;
                        case ".ps1":
                            await TextLoad();
                            break;
                        case ".docx":
                            try
                            {
                                //var cp = await sf.CopyAsync(ApplicationData.Current.TemporaryFolder, "temp.docx", NameCollisionOption.ReplaceExisting);
                                var str = await sf.OpenStreamForReadAsync();
                                var docx = WordprocessingDocument.Open(str, false);
                                var Body = docx.MainDocumentPart.Document.Body;
                                string ss = "";
                                foreach (var item3 in Body.ChildElements)
                                {
                                    ss += item3.InnerText + "\n";
                                }
                                TextBlock textBlock = new TextBlock() { Text = ss, FontSize = 28 };
                                docx.Dispose();
                                items.Children.Add(textBlock);
                            }
                            catch (Exception)
                            {

                            }
                            break;
                        case ".xlsx":
                            var xlsx = await ExcelHelper.GetSheetInfo(sf);
                            Grid grid = new Grid();
                            for (int a = 0; a < 10; a++)
                            {
                                grid.ColumnDefinitions.Add(new ColumnDefinition());

                                TextBlock textBlock = new TextBlock()
                                {
                                    Text = ((char)(a + 'A' - 1)).ToString(),
                                    Margin = new Thickness(10),
                                    FontSize = 28,
                                    HorizontalAlignment = HorizontalAlignment.Center
                                };
                                Grid.SetColumn(textBlock, a);
                                grid.Children.Add(textBlock);
                            }
                            for (int b = 0; b < 10; b++)
                            {
                                grid.RowDefinitions.Add(new RowDefinition());
                                TextBlock textBlock = new TextBlock()
                                {
                                    Text = (b).ToString(),
                                    Margin = new Thickness(10),
                                    FontSize = 28,
                                    HorizontalAlignment = HorizontalAlignment.Center
                                };
                                Grid.SetRow(textBlock, b);
                                grid.Children.Add(textBlock);
                            }

                            var item = xlsx[0];

                            List<Cell> sting = await ExcelHelper.GetCellValue(sf, item.Name);
                            foreach (Cell itemo in sting)
                            {
                                if (itemo != null)
                                {
                                    TextBlock textBlock = new TextBlock()
                                    {
                                        Text = itemo.InnerText,
                                        Margin = new Thickness(10),
                                        HorizontalAlignment = HorizontalAlignment.Center
                                        ,
                                        VerticalAlignment = VerticalAlignment.Center
                                    };
                                    string value = itemo.CellReference.Value;
                                    Regex regex = new Regex("[0-9]+");
                                    int row = Convert.ToInt32(regex.Match(value).Value);
                                    if (row > 10) { break; }
                                    string stringcol = value.Replace(regex.Match(value).Value, "");
                                    int colint = 0;
                                    for (int m = stringcol.Length - 1; m >= 0; m--)
                                    {
                                        colint += stringcol[m] - 'A';
                                    }
                                    if (colint > 10) { break; }
                                    Grid.SetRow(textBlock, row);
                                    Grid.SetColumn(textBlock, colint + 1);
                                    grid.Children.Add(textBlock);
                                }
                            }
                            items.Children.Add(grid);
                            break;
                        case ".pptx":
                            var strc = await sf.OpenStreamForReadAsync();
                            // Open the presentation as read-only.
                            int slidesCount = 0;
                            using (PresentationDocument presentationDocument = PresentationDocument.Open(strc, false))
                            {
                                PresentationPart presentationPart = presentationDocument.PresentationPart;
                                if (presentationPart != null)
                                {
                                    slidesCount = presentationDocument.PresentationPart.SlideParts.Count();
                                }
                            }

                            for (int p = 0; p < slidesCount; p++)
                            {
                                var texts = await PptHelper.GetAllTextInSlide(sf, p);
                                foreach (var item2 in texts)
                                {
                                    TextBlock textBlock = new TextBlock
                                    {
                                        FontSize = 28,
                                        Text = item2
                                    };
                                    items.Children.Add(textBlock);
                                }

                                TextBlock textBlock2 = new TextBlock
                                {
                                    FontSize = 28,
                                    Text = "Slide" + p,
                                    Margin = new Thickness(0, 100, 0, 100),
                                    HorizontalAlignment = HorizontalAlignment.Center
                                };
                                items.Children.Add(textBlock2);
                            }
                            break;
                        case ".java":
                            await TextLoad();
                            break;
                        case ".h":
                            await TextLoad();
                            break;
                        case ".hpp":
                            await TextLoad();
                            break;
                        case ".md":
                            await TextLoad();
                            break;
                        case ".json":
                            await TextLoad();
                            break;
                        case ".html":
                            await LoadWeb();
                            break;
                        case ".htm":
                            await LoadWeb();
                            break;
                        case ".bat":
                            await TextLoad();
                            break;
                        case ".cmd":
                            await TextLoad();
                            break;
                        case ".cad":
                            await TextLoad();
                            break;
                        case ".mp3":
                            LoadMedia();
                            break;
                        case ".avi":
                            LoadMedia();
                            break;
                        case ".wav":
                            LoadMedia();
                            break;
                        case ".mkv":
                            LoadMedia();
                            break;
                        case ".wmv":
                            LoadMedia();
                            break;
                        case ".mp4":
                            LoadMedia();
                            break;
                        case ".dwg":
                            CADLoad();
                            break;
                        case ".zip":
                            ZIPLoad(sf);
                            break;
                        default:
                            StorageItemThumbnail stream;
                            if (StorageItem.IStorageItem is StorageFile)
                            {
                                stream = await ((StorageFile)StorageItem.IStorageItem).GetThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.SingleItem, 1080);
                            }
                            else
                            {
                                return;
                            }

                            Image i = new Image();
                            var io = new BitmapImage();
                            await io.SetSourceAsync(stream);
                            i.Source = io;
                            i.VerticalAlignment = VerticalAlignment.Stretch;
                            i.HorizontalAlignment = HorizontalAlignment.Stretch;
                            i.Height = this.ActualHeight - 120;
                            i.Width = this.ActualWidth;
                            i.Stretch = Windows.UI.Xaml.Media.Stretch.Uniform;
                            items.Children.Add(i);
                            break;
                    }
                }
                else
                {
                    StorageItemThumbnail stream;
                    if (StorageItem.IStorageItem is StorageFolder)
                    {
                        stream = await ((StorageFolder)StorageItem.IStorageItem).GetThumbnailAsync(Windows.Storage.FileProperties.ThumbnailMode.SingleItem, 1080);
                    }
                    else
                    {
                        return;
                    }

                    Image i = new Image();
                    var io = new BitmapImage();
                    await io.SetSourceAsync(stream);
                    i.Source = io;
                    i.VerticalAlignment = VerticalAlignment.Stretch;
                    i.HorizontalAlignment = HorizontalAlignment.Stretch;
                    i.Height = this.ActualHeight - 120;
                    i.Width = this.ActualWidth;
                    i.Stretch = Windows.UI.Xaml.Media.Stretch.Uniform;
                    items.Children.Add(i);
                }
            }
            catch (Exception)
            {
                LoadFaild();
            }
        }

        private async Task ZIPLoad(StorageFile sf)
        {
            var s = await sf.OpenStreamForReadAsync();
            ZipArchive zipArchive = new ZipArchive(s, ZipArchiveMode.Read);

            ListView listView = new ListView();
            List<string> sa = new List<string>();
            foreach (var item in zipArchive.Entries)
            {
                sa.Add(item.FullName + "\t" + item.CompressedLength + "\t" + item.Length);
            }
            listView.ItemsSource = sa;
            GV.Children.Add(listView);

        }



        private async Task LoadPDF(StorageFile sf)
        {
            var doc = await PdfDocument.LoadFromFileAsync(sf);
            uint prevc = 5;
            if (doc.PageCount < 5) { prevc = doc.PageCount; }
            for (uint j = 0; j < prevc; j++)
            {
                var pdf = doc.GetPage(j);
                await pdf.PreparePageAsync();
                MemoryStream memoryStream = new MemoryStream();
                var output = memoryStream.AsRandomAccessStream();

                await pdf.RenderToStreamAsync(output);
                Image image = new Image();
                var im = new BitmapImage();
                im.SetSource(output);
                image.Source = im;

                items.Children.Add(image);
            }
        }

        private void LoadMedia()
        {

            MediaPlayerElement media = new MediaPlayerElement
            {
                Source = MediaSource.CreateFromStorageFile((StorageFile)StorageItem.IStorageItem),
                AreTransportControlsEnabled = true
            };
            media.TransportControls.Background = (Brush)Resources["SystemControlAcrylicWindowMediumHighBrush"];
            media.AutoPlay = true;
            media.HorizontalContentAlignment = HorizontalAlignment.Center;
            media.VerticalAlignment = VerticalAlignment.Stretch;
            media.HorizontalAlignment = HorizontalAlignment.Center;
            //image.Height = this.ActualHeight - 200;

            media.Stretch = Windows.UI.Xaml.Media.Stretch.Uniform;

            GV.Children.Add(media);
            return;
        }

        /// <summary>
        /// 加载网页
        /// </summary>
        /// <returns></returns>
        private async Task LoadWeb()
        {
            WebView webView = new WebView();
            webView.NavigateToString(await FileIO.ReadTextAsync(StorageItem.IStorageItem as StorageFile));
            webView.VerticalAlignment = VerticalAlignment.Stretch;
            webView.HorizontalAlignment = HorizontalAlignment.Stretch;
            webView.Height = it.ActualHeight - 120;
            webView.Width = it.ActualWidth;


            items.Children.Add(webView);
        }

        /// <summary>
        /// 加载文本
        /// </summary>
        /// <returns></returns>
        private async System.Threading.Tasks.Task TextLoad()
        {
            string ss;
            try
            {
                ss = await FileIO.ReadTextAsync(StorageItem.IStorageItem as StorageFile);
            }
            catch (Exception)
            {
                try
                {
                    ss = await FileIO.ReadTextAsync(StorageItem.IStorageItem as StorageFile, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                }
                catch (Exception)
                {

                    ss = await FileIO.ReadTextAsync(StorageItem.IStorageItem as StorageFile, Windows.Storage.Streams.UnicodeEncoding.Utf16LE);
                }  
            }
            

            TextBlock textBlock = new TextBlock() { Text = ss, FontSize = 28 };
            items.Children.Add(textBlock);
        }

        /// <summary>
        /// 加载图片
        /// </summary>
        private async void ImageLoad()
        {
            var stream = await ((StorageFile)StorageItem.IStorageItem).OpenReadAsync();
            Image image = new Image();

            var im = new BitmapImage();
            await im.SetSourceAsync(stream);
            image.Source = im;
            image.VerticalAlignment = VerticalAlignment.Stretch;
            image.HorizontalAlignment = HorizontalAlignment.Stretch;
            //image.Height = this.ActualHeight - 200;
            //image.Width = this.ActualWidth-100;
            image.Stretch = Windows.UI.Xaml.Media.Stretch.Uniform;

            GV.Children.Add(image);
        }


        /// <summary>
        /// 加载CAD
        /// </summary>
        private async void CADLoad()
        {
            byte[] buffer = new byte[1];
            Int32 PosBMP = 0, LenBMP = 0, BSize = 0;
            Int16 bitCount = 0;

            using (var stre = await ((StorageFile)StorageItem.IStorageItem).OpenAsync(FileAccessMode.Read))
            {
                var stream = stre.AsStream();
                using (BinaryReader dataReader = new BinaryReader(stream))
                {
                    stream.Seek(13, SeekOrigin.Begin);
                    int pos = dataReader.ReadInt32();
                    stream.Seek(pos + 30, SeekOrigin.Begin);
                    var type = dataReader.ReadByte();
                    if (type == 2)
                    {
                        PosBMP = dataReader.ReadInt32();
                        LenBMP = dataReader.ReadInt32();
                        stream.Seek(PosBMP + 14, SeekOrigin.Begin);
                        bitCount = dataReader.ReadInt16();
                        stream.Seek(PosBMP, SeekOrigin.Begin);

                        buffer = dataReader.ReadBytes(LenBMP);
                    }
                }
            }
            if (bitCount < 9)
            {
                BSize = 54 + 4 * (int)Math.Pow(2, bitCount) + LenBMP;
            }
            else
            {
                BSize = 54 + LenBMP;
            }


            MemoryStream memoryStream = new MemoryStream();

            using (BinaryWriter dataWriter = new BinaryWriter(memoryStream))
            {
                dataWriter.Write((Int16)19778);
                dataWriter.Write(BSize);
                dataWriter.Write((Int16)0);
                dataWriter.Write((Int16)0);
                dataWriter.Write(14 + 40 + 1024);
                dataWriter.Write(buffer);
                memoryStream.Seek(0, SeekOrigin.Begin);
                Image image = new Image();

                var im = new BitmapImage();
                await im.SetSourceAsync(memoryStream.AsRandomAccessStream());
                image.Source = im;
                image.VerticalAlignment = VerticalAlignment.Stretch;
                image.HorizontalAlignment = HorizontalAlignment.Stretch;
                //image.Height = this.ActualHeight - 200;
                //image.Width = this.ActualWidth-100;
                image.Stretch = Windows.UI.Xaml.Media.Stretch.Uniform;

                GV.Children.Add(image);

            }



        }

        /// <summary>
        /// 加载Faild
        /// </summary>
        private void LoadFaild()
        {
            TextBlock textBlock = new TextBlock() { Text = "We can not Open the file", FontSize = 48, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            items.Children.Add(textBlock);
        }


        //关闭预览
        private void UserControl_KeyUp(object sender, Windows.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            Close();
        }

        public void Close()
        {
            this.Visibility = Visibility.Collapsed;
            try
            {
                GV.Children.Remove(GV.Children.Last());
            }
            catch (Exception)
            {
            }
            
        }

        private void AppBarButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
         
        }

        private void AppBarLock_Click(object sender, RoutedEventArgs e)
        {
            if (isLocked)
            {
                ABlock.Icon = new SymbolIcon(Symbol.Pin);
                this.Visibility = Visibility.Collapsed;
            }
            else
            {
                ABlock.Icon = new SymbolIcon(Symbol.UnPin);
            }
            isLocked = !isLocked;
        }

        private void UserControl_ManipulationCompleted(object sender, Windows.UI.Xaml.Input.ManipulationCompletedRoutedEventArgs e)
        {
            if (e.Cumulative.Scale <0.6)
            {
                this.Visibility = Visibility.Collapsed;
                e.Handled = true;
            }
        }
    }
}
