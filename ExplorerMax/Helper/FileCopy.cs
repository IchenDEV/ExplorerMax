using Microsoft.Toolkit.Uwp.Helpers;
using Microsoft.Toolkit.Uwp.Notifications;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Windows.ApplicationModel.Core;
using Windows.ApplicationModel.Resources;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.UI.Notifications;
using Windows.UI.Popups;

namespace Explorer
{
    public class FileCopy : INotifyPropertyChanged
    {
        public enum CopyStatus
        {
            none, Copying, canceled, paused, finshed, failed
        }

        #region 用于数据绑定更新
        public event PropertyChangedEventHandler PropertyChanged = delegate { };

        public async void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            try
            {
                await CoreApplication.GetCurrentView().Dispatcher.AwaitableRunAsync(() =>
                {
                    this.PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
                });
            }
            catch (Exception)
            {

            }
        }
        #endregion

        public delegate void FinishedHandler();

        public void SentToast()
        {
            ToastContent content = new ToastContent()
            {
                Visual = new ToastVisual()
                {
                    BindingGeneric = new ToastBindingGeneric()
                    {
                        Children =
            {
                new AdaptiveText()
                {
                    Text = new BindableString("cuurrentfile")
                },

                new AdaptiveProgressBar()
                {
                    Title =  ResourceLoader.GetForCurrentView("Resources").GetString("MCopy.Text"),
                    Value = new BindableProgressBarValue("progressValue"),
                    ValueStringOverride =new BindableString("progressValueString"),
                    Status =new BindableString("progressStatus")
                }
            }
                    }
                }
            };

            // Generate the toast notification
            var toast = new ToastNotification(content.GetXml())
            {

                // Assign the tag and group
                Tag = Source.Path,
                Group = "Copy",

                // Assign initial NotificationData values
                // Values must be of type string
                Data = new NotificationData()
            };
            toast.Data.Values["progressValue"] = "0";
            toast.Data.Values["progressValueString"] = "/ ";
            toast.Data.Values["progressStatus"] = "Copying...";
            toast.Data.Values["cuurrentfile"] = "";
            // Provide sequence number to prevent out-of-order updates, or assign 0 to indicate "always update"
            toast.Data.SequenceNumber = 1;

            // Show the toast notification to the user
            ToastNotificationManager.CreateToastNotifier().Show(toast);
        }

        public  void UpdateProgress()
        {
            // Construct a NotificationData object;
            string tag = Source.Path;
            string group = "Copy";

            // Create NotificationData and make sure the sequence number is incremented
            // since last update, or assign 0 for updating regardless of order
            var data = new NotificationData
            {
                SequenceNumber = 2
            };

            // Assign new values
            // Note that you only need to assign values that changed. In this example
            // we don't assign progressStatus since we don't need to change it
            data.Values["progressValue"] = (CurrentProgress / 100).ToString();
            data.Values["progressValueString"] = fileID + "/" + filecount + ResourceLoader.GetForCurrentView("Resources").GetString("Files"); ;
            data.Values["cuurrentfile"] = CurrentFileName;
            data.Values["progressStatus"] = CurrentCopyStatus.ToString();
            // Update the existing notification's data by using tag/group
            ToastNotificationManager.CreateToastNotifier().Update(data, tag, group);

        }

        /// <summary>
        /// 完成
        /// </summary>
        public event FinishedHandler Finished;

        readonly IStorageItem Source;
        private readonly StorageFolder Dest;

        public CopyStatus CurrentCopyStatus { get; set; }
        public FileCopy(IStorageItem s1, StorageFolder s2)
        {
            Source = s1;
            Dest = s2;
        }
        bool token = new bool();

        public async Task Initialize()
        {
            AllFileSize = await GetFileSize(Source);

        }

        int filecount = 0;
        double _currentSpeed = 0;
        double _currentFileProgress = 0;
        string _currentFileName = "";
        double _currentProgress = 0;
        ulong _allFileSize = 1;
        ulong _finishFileSize = 0;
        private readonly uint BufferSize = Settings.BufferSize;

        ulong filePosion;
        int fileID;

        public double CurrentFileProgress
        {
            get => _currentFileProgress; set
            {
                _currentFileProgress = value; OnPropertyChanged();
              UpdateProgress();
            }
        }
        public string CurrentFileName { get => _currentFileName; set { _currentFileName = value; OnPropertyChanged(); } }
        public double CurrentProgress { get => _currentProgress; set { _currentProgress = value; OnPropertyChanged(); UpdateProgress(); } }
        public ulong AllFileSize { get => _allFileSize; set { _allFileSize = value; OnPropertyChanged(); } }
        public ulong FinishFileSize
        {
            get => _finishFileSize;
            set { _finishFileSize = value; CurrentProgress = (double)value / AllFileSize * 100; OnPropertyChanged(); }
        }

        public double CurrentSpeed { get => _currentSpeed; set { _currentSpeed = value; OnPropertyChanged(); } }

        /// <summary>
        /// 开始复制
        /// </summary>
        /// <returns></returns>
        public async Task Copy()
        {
            await Initialize();
            token = false;
            CurrentCopyStatus = CopyStatus.Copying;

            try
            {

                if (Source.Path != Dest.Path)
                {
                    if (Source is StorageFile sf)
                    {
                        if ((await sf.GetParentAsync()).Path == Dest.Path)
                        {
                            Finished();
                            return;
                        }
                    }
                    if (await Dest.TryGetItemAsync(Source.Name) == null)
                    {
                        SentToast();
                        await CopyFile(Source, Dest, CreationCollisionOption.OpenIfExists);
                        if (CurrentCopyStatus == CopyStatus.Copying)
                        {

                            CurrentCopyStatus = CopyStatus.finshed;

                             UpdateProgress();
                            Finished();

                        }
                    }
                    else
                    {
                        MessageDialog messageDialog = new MessageDialog(ResourceLoader.GetForCurrentView("Resources").GetString("FindSameName"));
                        UICommand uICommand = new UICommand
                        {
                            Label = ResourceLoader.GetForCurrentView("Resources").GetString("Replace")
                        };
                        uICommand.Invoked += new UICommandInvokedHandler(async (UICommand) =>
                        {
                            SentToast();
                            await (await Dest.TryGetItemAsync(Source.Name)).DeleteAsync(StorageDeleteOption.PermanentDelete);
                            await CopyFile(Source, Dest, CreationCollisionOption.ReplaceExisting);
                            if (CurrentCopyStatus == CopyStatus.Copying)
                            {
                                CurrentCopyStatus = CopyStatus.finshed;
                               UpdateProgress();
                                Finished();

                            }
                        });

                        UICommand uICommand2 = new UICommand
                        {
                            Label = ResourceLoader.GetForCurrentView("Resources").GetString("cancel")
                        };
                        uICommand2.Invoked += new UICommandInvokedHandler((UICommand) =>
                        {
                            Finished();
                        });
                        UICommand uICommand3 = new UICommand
                        {
                            Label = ResourceLoader.GetForCurrentView("Resources").GetString("GUN")
                        };
                        uICommand3.Invoked += new UICommandInvokedHandler(async (UICommand) =>
                        {
                            SentToast();

                            await CopyFile(Source, Dest, CreationCollisionOption.GenerateUniqueName);
                            if (CurrentCopyStatus == CopyStatus.Copying)
                            {
                                CurrentCopyStatus = CopyStatus.finshed;
                                 UpdateProgress();
                                Finished();
                            }
                        });
                        messageDialog.Commands.Add(uICommand);
                        messageDialog.Commands.Add(uICommand2);
                        messageDialog.Commands.Add(uICommand3);
                        await messageDialog.ShowAsync();


                    }
                }
                else
                {
                    CurrentCopyStatus = CopyStatus.failed;
                    Finished();
                }

            }
            catch (Exception)
            {
                CurrentCopyStatus = CopyStatus.failed;
                UpdateProgress();
                Finished();
            }

           UpdateProgress();
        }

        /// <summary>
        /// 暂停
        /// </summary>
        public void Pause()
        {
            CurrentCopyStatus = CopyStatus.paused;
             UpdateProgress();
            token = true;
        }

        /// <summary>
        /// 取消
        /// </summary>
        public async void Cancel()
        {
            try
            {
                if (CurrentCopyStatus != CopyStatus.finshed)
                {
                    CurrentCopyStatus = CopyStatus.canceled;
                    token = true;
                    UpdateProgress();
                    await Dest.DeleteAsync(StorageDeleteOption.PermanentDelete);
                }

            }
            catch (Exception)
            {
                Finished();
            }


        }

        /// <summary>
        /// 恢复
        /// </summary>
        /// <returns></returns>
        public async Task Resume()
        {
            token = false;
            CurrentCopyStatus = CopyStatus.Copying;
            await CopyFile(Source, Dest, CreationCollisionOption.ReplaceExisting);
            if (CurrentCopyStatus == CopyStatus.Copying)
            {
                CurrentCopyStatus = CopyStatus.finshed;
                 UpdateProgress();
                Finished();
            }
        }


        int RfileID = 0;
        private ulong Fin = 0;

        private async Task CopyFile(IStorageItem s1, StorageFolder s2, CreationCollisionOption sc)
        {
            RfileID = 0;
            if (s1 is StorageFile s3)
            {
                await CopyFile(s3, s2, sc);
            }
            else if (s1 is StorageFolder s4)
            {
                await CopyFile(s4, s2, sc);
            }
            if (token)
            {
                CurrentCopyStatus = CopyStatus.paused;
                return;
            }


        }
        private async Task CopyFile(StorageFolder s1, StorageFolder s2, CreationCollisionOption sc)
        {
            var items = await s1.GetItemsAsync();
            var s3 = await s2.CreateFolderAsync(s1.Name, CreationCollisionOption.OpenIfExists);
            foreach (var item in items)
            {
                if (item is StorageFile file)
                {
                    await CopyFile(file, s3, sc);
                }
                else if (item is StorageFolder folder)
                {
                    await CopyFile(folder, s3, sc);
                }
                if (token)
                {
                    CurrentCopyStatus = CopyStatus.paused;
                    return;
                }
            }



        }
        private async Task CopyFile(StorageFile s1, StorageFolder s2, CreationCollisionOption sc)
        {
            if (fileID > RfileID)
            {
                RfileID++;
            }
            else
            {

                CurrentFileName = s1.Name;
                var size = Convert.ToDouble((await s1.GetBasicPropertiesAsync()).Size);
                Fin = FinishFileSize;
                using (var ReadStream = await s1.OpenAsync(FileAccessMode.Read))
                {
                    using (var WriteStream = await (await s2.CreateFileAsync(s1.Name, sc)).OpenAsync(FileAccessMode.ReadWrite))
                    {
                        ulong Position = filePosion;
                        for (int i = 0; ; i++)
                        {
                            var buffer = new Windows.Storage.Streams.Buffer(BufferSize);
                            ReadStream.Seek(Position);
                            await ReadStream.ReadAsync(buffer, buffer.Capacity, InputStreamOptions.Partial);
                            WriteStream.Seek(Position);

                            Progress<uint> ip = new Progress<uint>(FileProgress);
                            await WriteStream.WriteAsync(buffer).AsTask(ip);

                            FinishFileSize += buffer.Length;

                            await WriteStream.FlushAsync();

                            Position = WriteStream.Position;
                            filePosion = Position;

                            if (buffer.Length < buffer.Capacity)
                            {
                                filePosion = 0;
                                break;
                            }
                            if (token)
                            {
                                CurrentCopyStatus = CopyStatus.paused;
                                return;
                            }
                            GC.Collect();
                        }
                        RfileID++;
                        fileID++;
                    }
                }
            }
        }


        private void FileProgress(uint obj)
        {
            FinishFileSize = Fin + obj;
        }

        private void Ip_ProgressChanged(object sender, uint e)
        {

        }

        private async Task<ulong> GetFileSize(StorageFile s1)
        {
            var Properties = await s1.GetBasicPropertiesAsync();
            filecount++;
            return Properties.Size;
        }
        private async Task<ulong> GetFileSize(StorageFolder s1)
        {
            var items = await s1.GetItemsAsync();
            ulong allSize = 0;
            foreach (var item in items)
            {
                if (item is StorageFile file)
                {
                    allSize += await GetFileSize(file);
                }
                else if (item is StorageFolder folder)
                {
                    allSize += await GetFileSize(folder);
                }
            }
            return allSize;
        }
        private async Task<ulong> GetFileSize(IStorageItem s1)
        {
            if (s1 is StorageFile s3)
            {
                return await GetFileSize(s3);
            }
            else if (s1 is StorageFolder s4)
            {
                return await GetFileSize(s4);
            }
            return 0;
        }
    }
}
