using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.ApplicationModel.Core;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

// https://go.microsoft.com/fwlink/?LinkId=402352&clcid=0x804 上介绍了“空白页”项模板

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

            PivotItem pivotItem = new PivotItem();
            Frame f1 = new Frame();
            pivotItem.Content = f1;
            StackPanel st = new StackPanel();
            st.Margin = new Thickness(20, 0, 0, 0);
            st.Orientation = Orientation.Horizontal;
            TextBlock tb = new TextBlock();
            tb.Text = "Folder 0";
            Button button = new Button();
            button.Content = "+";
            button.Click += Button_Click;       
            st.Children.Add(tb);
            st.Children.Add(button);

            pivotItem.Header = st;
            f1.Navigate(typeof(main));
            clover.Items.Add(pivotItem);
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            (sender as Button).Visibility = Visibility.Collapsed;

            PivotItem pivotItem = new PivotItem();
            Frame f1 = new Frame();
            pivotItem.Content = f1;
            StackPanel st = new StackPanel();
            st.Orientation = Orientation.Horizontal;
            TextBlock tb = new TextBlock();
            tb.Text = "Folder "+clover.Items.Count;
            Button button = new Button();
            button.Content = "+";
            button.Click += Button_Click;
            st.Children.Add(tb);
            st.Children.Add(button);

            pivotItem.Header = st;
            f1.Navigate(typeof(main));
            clover.Items.Add(pivotItem);
        }
    }
}
