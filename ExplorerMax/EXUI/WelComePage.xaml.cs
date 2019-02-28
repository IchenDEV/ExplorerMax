using System;
using Windows.UI.Shell;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;

// https://go.microsoft.com/fwlink/?LinkId=234238 上介绍了“空白页”项模板

namespace Explorer
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class WelComePage : Page
    {
        public WelComePage()
        {
            this.InitializeComponent();
            for (int i = 1; i <=3; i++)
            {
                Image image = new Image
                {
                    Source = new BitmapImage(new Uri(String.Format("ms-appx:///Assets/{0}.png", i)))
                };
                CarouselControl.Items.Add(image);
            }
           
        }

        private async  void Button_Click(object sender, RoutedEventArgs e)
        {
            bool isPinningAllowed = TaskbarManager.GetDefault().IsPinningAllowed;
            bool isPinned = await TaskbarManager.GetDefault().IsCurrentAppPinnedAsync();

            if (isPinned)
            {
                // The app is already pinned--no point in asking to pin it again!
            }
            else
            {
                //The app is not pinned. 
          isPinned = await TaskbarManager.GetDefault().RequestPinCurrentAppAsync();
            }

            Frame rootFrame = Window.Current.Content as Frame;
   
                // 当导航堆栈尚未还原时，导航到第一页，
                // 并通过将所需信息作为导航参数传入来配置
                // 参数
                rootFrame.Navigate(typeof(MainPage));
            
        }
    }
}
