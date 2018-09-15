using Microsoft.Toolkit.Uwp.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.Storage;

namespace Explorer
{
   
   public static  class Settings
    {



     static    LocalObjectStorageHelper localObjectStorageHelper = new LocalObjectStorageHelper();
        /// <summary>
        /// 当文件夹树中文件夹超过V时不释放
        /// </summary>
        public static  int UnRreleaseTreeMoreThan {
            get
            {
                string keySimpleObject = "UnRreleaseTreeMoreThan";
                try
                {
                    return localObjectStorageHelper.Read<int>(keySimpleObject);
                }
                catch (Exception)
                {
                    localObjectStorageHelper.Save(keySimpleObject, 10);
                    return 10;
                }
            }
            set
            {
                string keySimpleObject = "UnRreleaseTreeMoreThan";
                localObjectStorageHelper.Save(keySimpleObject, value);
            }
        }

        public static uint BufferSize
        {
            get
            {
                string keySimpleObject = "BufferSize";
                try
                {
                    if (localObjectStorageHelper.Read<ulong>(keySimpleObject) == 0)
                    {
                        localObjectStorageHelper.Save(keySimpleObject, 24 * 1024 * 1024);
                        return 24 * 1024 * 1024;
                    }
                    else
                    {
                        return localObjectStorageHelper.Read<uint>(keySimpleObject);
                    }
                }
                catch (Exception)
                {
                    localObjectStorageHelper.Save(keySimpleObject, 24*1024*1024);
                    return 24 * 1024 * 1024;
                }
            }
            set
            {
                string keySimpleObject = "BufferSize";
                localObjectStorageHelper.Save(keySimpleObject, value);
            }
        }


        public static uint LoaditemsCounts
        {
            get
            {
                string keySimpleObject = "LoaditemsCount";
                try
                {
                   uint ans= (uint)localObjectStorageHelper.Read<int>(keySimpleObject);
                    if (ans <= 0)
                    {
                        localObjectStorageHelper.Save(keySimpleObject, 15);
                        return 15;
                    }
                    else
                    {
                        return ans;
                    }
                }
                catch (Exception)
                {
                    return 15;
                }
            }
            set
            {
                string keySimpleObject = "LoaditemsCount";
                localObjectStorageHelper.Save(keySimpleObject, value);
            }
        }

        public static uint GVitemWidth
        {
            get
            {
                string keySimpleObject = "GVitemWidth";
                try
                {
                    uint ans = (uint)localObjectStorageHelper.Read<int>(keySimpleObject);
                    if (ans <= 0)
                    {
                        localObjectStorageHelper.Save(keySimpleObject, 80);
                        return 80;
                    }
                    else
                    {
                        return ans;
                    }
                }
                catch (Exception)
                {
                    return 80;
                }
            }
            set
            {
                string keySimpleObject = "GVitemWidth";
                localObjectStorageHelper.Save(keySimpleObject, value);
            }
        }

        public static ViewMode CurrentViewMode
        {
            get
            {
                string keySimpleObject = "CurrentViewMode";
                try
                {
                    return localObjectStorageHelper.Read<ViewMode>(keySimpleObject);
                }
                catch (Exception)
                {
                    localObjectStorageHelper.Save(keySimpleObject, ViewMode.GVSingle);
                    return ViewMode.GVSingle;
                }
            }
            set
            {
                string keySimpleObject = "CurrentViewMode";
                localObjectStorageHelper.Save(keySimpleObject, value);
            }
        }


        public static bool IsShowExtName
        {
            get
            {
                string keySimpleObject = "isShowExtName";
                try
                {
                   var bs= localObjectStorageHelper.Read<bool>(keySimpleObject);
                    localObjectStorageHelper.Save(keySimpleObject, bs);
                    return bs;
                }
                catch (Exception)
                {
                    localObjectStorageHelper.Save(keySimpleObject, true);
                    return true;
                }
            }
            set
            {
                string keySimpleObject = "isShowExtName";
                localObjectStorageHelper.Save(keySimpleObject, value);
            }
        }

        public static bool IsShowMutiSelectBox
        {
            get
            {
                string keySimpleObject = "isShowMutiSelectBox";
                try
                {
                    var bs = localObjectStorageHelper.Read<bool>(keySimpleObject);
                    localObjectStorageHelper.Save(keySimpleObject, bs);
                    return bs;
                }
                catch (Exception)
                {
                    localObjectStorageHelper.Save(keySimpleObject, true);
                    return true;
                }
            }
            set
            {
                string keySimpleObject = "isShowMutiSelectBox";
                localObjectStorageHelper.Save(keySimpleObject, value);
            }
        }

        public static bool IsShowToolBox
        {
            get
            {
                string keySimpleObject = "isShowToolBox";
                try
                {
                    var bs = localObjectStorageHelper.Read<bool>(keySimpleObject);
                    localObjectStorageHelper.Save(keySimpleObject, bs);
                    return bs;
                }
                catch (Exception)
                {
                    localObjectStorageHelper.Save(keySimpleObject, true);
                    return true;
                }
            }
            set
            {
                string keySimpleObject = "isShowToolBox";
                localObjectStorageHelper.Save(keySimpleObject, value);
            }
        }

       static  RoamingObjectStorageHelper roamingObjectStorageHelper = new RoamingObjectStorageHelper();

        public static bool IsVIP
        {
            get
            {
                string keySimpleObject = "IsVIP";
                try
                {
                    var bs = roamingObjectStorageHelper.Read<bool>(keySimpleObject);
                    roamingObjectStorageHelper.Save(keySimpleObject, bs);
                    return bs;
                }
                catch (Exception)
                {
                    roamingObjectStorageHelper.Save(keySimpleObject, false);
                    return false;
                }
            }
            set
            {
                string keySimpleObject = "IsVIP";
                roamingObjectStorageHelper.Save(keySimpleObject, value);
            }
        }
    }
}
