using Microsoft.Toolkit.Uwp.Helpers;
using Microsoft.Toolkit.Uwp.UI.Controls;
using System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace Explorer
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class MainPage : Page
    {
        public MainPage()
        {
            this.InitializeComponent();
        }

        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            Window.Current.SetTitleBar(title);
            TabViewItem tab = new TabViewItem();
            tab.Background = (Brush)Resources["SystemControlAcrylicWindowBrush"];
            Main mp = null;
            base.OnNavigatedTo(e);
            //这个e.Parameter是获取传递过来的参数
            if (e != null)//判断不是null
            {
                var uri = (string)e.Parameter;//获得传送的数据
               
             
                       if (uri != "")
                       {
                           try
                           {
                               mp = new Main(uri);
                           }
                           catch { }
                       }
                       else
                       {
                           mp = new Main();
                       }

            }
            TabIni(tab, mp);
        }

        private void AddTabButtonUpper_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                TabViewItem tab = new TabViewItem();
                tab.Background = (Brush)Resources["SystemControlAcrylicWindowBrush"];
                Main mp = new Main();
                TabIni(tab, mp);
            }
            catch { }
            titleBar();
        }

        private void TabIni(TabViewItem tab, Main mp)
        {
            mp.PathChanged += (s) =>
            {
                tab.Header = s.DisplayName;
                if (s.SpecialPath == SpecialPath.Quick)
                {
                    tab.Icon = new SymbolIcon(Symbol.Favorite);
                }
                else if (s.SpecialPath == SpecialPath.ThisPCRoot)
                {
                    tab.Icon = new SymbolIcon(Symbol.Keyboard);
                }
                else if (s.SpecialPath == SpecialPath.Music)
                {
                    tab.Icon = new SymbolIcon(Symbol.MusicInfo);
                }
                else if (s.SpecialPath == SpecialPath.Video)
                {
                    tab.Icon = new SymbolIcon(Symbol.Video);
                }
                else if (s.SpecialPath == SpecialPath.Picture)
                {
                    tab.Icon = new SymbolIcon(Symbol.Pictures);
                }
                else
                {
                    tab.Icon = new SymbolIcon(Symbol.Folder);
                }
            };
            tab.Content = mp;
            tab.Icon = new SymbolIcon(Symbol.Folder);
            tab.Header = "Home";
            Tabs.Items.Add(tab);
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            ((Tabs.SelectedItem as TabViewItem).Content as Main).ChangeToolbox();
        }
        private void Tabs_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            titleBar();
        }
        private void Tabs_TabClosing(object sender, TabClosingEventArgs e)
        {
            titleBar();
        }

        /// <summary>
        /// 用于标题栏Tab的对齐
        /// </summary>
        private void titleBar()
        {
            int count = Tabs.Items.Count;
            int px = (int)Window.Current.CoreWindow.Bounds.Width - ((48 * (count + 1)) + 200);
            if (px > 48)
            {
                title.Width = px;
            }
            else
            {
                title.Width = 200;
            }
            Window.Current.SetTitleBar(title);
            GC.Collect();
        }

    }
}
