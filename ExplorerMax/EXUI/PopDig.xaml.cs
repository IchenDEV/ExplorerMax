using System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
namespace Explorer.EXUI
{
    public sealed partial class PopDig : Grid
    {
        public delegate void act();
        public act ExitProgress = new act(() => { });
        public PopDig()
        {
            this.InitializeComponent();
        }
        public void Load()
        {
            exit.SkipToFill();
            sb.Begin();
        }
        public void Exit()
        {
            exit.Begin();
            exit.Completed += Exit_Completed;
        }
        private void AppBarButton_Click(object sender, RoutedEventArgs e)
        {
            Exit();
            ExitProgress();

        }
        private void Exit_Completed(object sender, object e)
        {
            this.Visibility = Visibility.Collapsed;
        }

        private void Grid_Loaded(object sender, RoutedEventArgs e)
        {
            while (this.Visibility == Visibility.Collapsed) ;
            Load();
        }
    }
}
