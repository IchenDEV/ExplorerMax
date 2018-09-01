using Explorer.Helper;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Windows.ApplicationModel.Core;
using Windows.Storage;

namespace Explorer
{
    public enum SpecialPath
    {
        ThisPC, ThisPCRoot, Quick, Picture, Video, Music
    }
    public enum DataSize
    {
        B, KB, MB, GB, TB
    }
    public class StorageItem : INotifyPropertyChanged
    {
        #region 用于数据绑定更新
        public event PropertyChangedEventHandler PropertyChanged = delegate { };

        public void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            this.PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
        }
        #endregion
        private IStorageItem _iStorageItem;
        private string _type;
        private string _displayName;
        private ulong _size;
        private string _mDate;
        private bool _isChecked;

        public string DisplayName { get => _displayName; set => _displayName = value; }
        public ulong Size { get => _size; set { _size = value; OnPropertyChanged(); } }
        public string MDate { get => _mDate; set { _mDate = value; OnPropertyChanged(); } }
        public string Type { get => _type; set { _type = value; OnPropertyChanged(); } }
        public string Path { get; set; }
        public string Token { get; set; }
        public bool IsChecked
        {
            get
            {
                return _isChecked;
            }

            set
            {
                _isChecked = value; OnPropertyChanged();
            }
        }
        public IStorageItem IStorageItem
        {
            get => _iStorageItem; set
            {
                _iStorageItem = value;
                Inv(value);
            }
        }

        private async void Inv(IStorageItem value)
        {
            if (value is StorageFile sfile)
            {
                var p = await sfile.GetBasicPropertiesAsync();

                DisplayName = sfile.DisplayName;
                Path = sfile.Path;
                MDate = p.DateModified.DateTime.ToString();
                Size = p.Size;
                Type = sfile.DisplayType;

            }
            else if (value is StorageFile sFolder)
            {
                var p = await sFolder.GetBasicPropertiesAsync();

                DisplayName = sFolder.DisplayName;
                Path = sFolder.Path;
                MDate = p.DateModified.ToString();
                Type = "文件夹";
                Size = 0;

            }
        }

        public SpecialPath SpecialPath { get; set; }

    }

    public class Disk: StorageItem
    {
    public    Int64 FreeSpace { get; set; }
   public    Int64 Capacity { get; set; }
    }

    public class FileCopyModel
    {
        public IStorageItem Sourec { get; set; }
        public StorageFolder Dest { get; set; }
        public CoreApplicationView ApplicationView { get; set; }
    }
    public class FileHashModel
    {
        public IStorageItem Sourec { get; set; }
        public List<Hash> HashType { get; set; }
        public CoreApplicationView ApplicationView { get; set; }
    }
}
