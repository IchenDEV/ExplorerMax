using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.Services.Store;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

// The User Control item template is documented at https://go.microsoft.com/fwlink/?LinkId=234236

namespace Explorer.EXUI
{
    public sealed partial class Store : UserControl
    {
        public Store()
        {
            this.InitializeComponent();
            exit.Completed += Exit_Completed;
        }
        public delegate void DoneHandler();
        public event DoneHandler Done;
        private StoreContext context = null;
        public async void GetAppInfo()
        {
            sb.Begin();
            if (context == null)
            {
                context = StoreContext.GetDefault();
                // If your app is a desktop app that uses the Desktop Bridge, you
                // may need additional code to configure the StoreContext object.
                // For more info, see https://aka.ms/storecontext-for-desktop.
            }

            string[] productKinds = { "Durable" };
            List<String> filterList = new List<string>(productKinds);

            // Specify the Store IDs of the products to retrieve.
            string[] storeIds = new string[] { "9MWZQFSD7LHR" };

            workingProgressRing.IsActive = true;
            StoreProductQueryResult queryResult =
                await context.GetStoreProductsAsync(filterList, storeIds);
            workingProgressRing.IsActive = false;

            if (queryResult.ExtendedError != null)
            {
                apg.Visibility = Visibility.Visible;
                return;
            }

            foreach (KeyValuePair<string, StoreProduct> item in queryResult.Products)
            {
                // Access the Store info for the product.
                StoreProduct product = item.Value;
                tb.Text =product.Price.FormattedBasePrice;
                Buybt.IsEnabled = true;
                // Use members of the product object to access info for the product...
            }


            // Display the price of the app.
           
         
        }

        private void AppBarButton_Click(object sender, RoutedEventArgs e)
        {    
            exit.Begin();
           
        }

        private void Exit_Completed(object sender, object e)
        {
            this.Visibility = Visibility.Collapsed;
        }

        private void Buybt_Click(object sender, RoutedEventArgs e)
        {
            PurchaseAddOn("9MWZQFSD7LHR");
        }

        public async void PurchaseAddOn(string storeId)
        {
            if (context == null)
            {
                context = StoreContext.GetDefault();
                // If your app is a desktop app that uses the Desktop Bridge, you
                // may need additional code to configure the StoreContext object.
                // For more info, see https://aka.ms/storecontext-for-desktop.
            }

            workingProgressRing.IsActive = true;
            StorePurchaseResult result = await context.RequestPurchaseAsync(storeId);
            workingProgressRing.IsActive = false;

            // Capture the error message for the operation, if any.
            string extendedError = string.Empty;
            if (result.ExtendedError != null)
            {
                extendedError = result.ExtendedError.Message;
            }

            switch (result.Status)
            {
                case StorePurchaseStatus.AlreadyPurchased:
                aps.Text = "Already purchased";
                    Settings.IsVIP = true;
                    Buybt.IsEnabled =false;
                    Done();
                    exit.Begin();
                    break;

                case StorePurchaseStatus.Succeeded:
                 aps.Text = "Thanks";
                    Buybt.IsEnabled = false;
                    Settings.IsVIP = true;
                    Done();
                    exit.Begin();
                    break;

                case StorePurchaseStatus.NotPurchased:
                    aps.Text = "Sorry";
                       
                    break;

                case StorePurchaseStatus.NetworkError:
                   aps.Text = "Err." +
                        "ExtendedError: " + extendedError;
                    break;

                case StorePurchaseStatus.ServerError:
                   aps.Text = "Err." +
                        "ExtendedError: " + extendedError;
                    break;

                default:
                  aps.Text = "Err." +
                        "ExtendedError: " + extendedError;
                    break;
            }
            apg.Visibility = Visibility.Visible;
        }
    }
}
