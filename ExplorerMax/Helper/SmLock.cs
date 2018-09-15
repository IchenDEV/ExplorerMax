using Microsoft.Toolkit.Uwp.Helpers;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Windows.ApplicationModel.Core;
using Windows.Storage;
using Windows.UI.ViewManagement;

namespace Explorer.Helps
{
    public class SmLock : INotifyPropertyChanged
    {
     public   CoreApplicationView cv;
        #region 用于数据绑定更新
        public event PropertyChangedEventHandler PropertyChanged = delegate { };

        public async void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            if (cv != null)
            {
                await cv.Dispatcher.AwaitableRunAsync(() =>
                {
                    this.PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
                });
            }

        }
        #endregion

        private int _EnProgress;
        private double _DeProgress;

        public int EnProgress { get { return _EnProgress; } set { _EnProgress = value; OnPropertyChanged(); } }
        public double DeProgress { get { return _DeProgress; } set { _DeProgress = value; OnPropertyChanged(); } }

        public int BufferSize = 1024 * 1024;

        /// <summary>
        /// 文件加密
        /// </summary>
        /// <param name="srcFile">源文件</param>
        /// <param name="dstFile">目标文件</param>
        /// <param name="password">加密密码</param>
        /// <param name="progress">回调进度</param>
        /// <param name="overwrite">是否覆盖已有目标文件</param>
        /// <returns>
        /// >0：操作成功（操作共计秒数）
        /// -11：要加密的文件不存在
        /// -12：加密后的目标文件已存在
        /// -404：未知错误，操作失败
        /// </returns>
        public async Task Encrypt(StorageFile sf, string dstFile, Aes aesAlg)
        {
            await Task.Run(async () => { 


           var fileInfo = await sf.GetBasicPropertiesAsync();
            double allSize = fileInfo.Size;
            double finishSize = 0;
            using (var fsRead = ((await sf.OpenReadAsync()).AsStream()))
            {
                using (FileStream fsWrite = new FileStream(dstFile, FileMode.Create))
                {
                    try
                    {

                        //写入文件源数据
                        int readCount = 0;
                        byte[] buffer = new byte[BufferSize];
                        while ((readCount = fsRead.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            finishSize += readCount;
                            try
                            {

                     
                                    EnProgress = Convert.ToInt32(finishSize / allSize * 100);
                            

                            }
                            catch (Exception)
                            {

                                throw;
                            }



                            if (readCount != buffer.Length)
                            {
                                byte[] temp = new byte[readCount];
                                System.Buffer.BlockCopy(buffer, 0, temp, 0, readCount);
                                byte[] enbyte = Encrypt_Aes(temp, aesAlg);
                                fsWrite.Write(enbyte, 0, enbyte.Length);
                            }
                            else
                            {
                                byte[] enbyte = Encrypt_Aes(buffer, aesAlg);

                                fsWrite.Write(enbyte, 0, enbyte.Length);
                            }

                        }
                        return ;//操作成功
                    }
                    catch (Exception e)
                    {
                    }
                }
                //加密失败后，删除加密的文件
                try { File.Delete(dstFile); } catch (Exception e) { }
            }

        });

            return;//未知错误，操作失败
        }

        public async Task<bool> Decrypt(StorageFile sf, StorageFile di, Aes aesAlg)
        {
         
                var fileInfo = await sf.GetBasicPropertiesAsync();
                double allSize = fileInfo.Size;
                double finishSize = 0;


                using (var fsRead = ((await sf.OpenAsync(FileAccessMode.ReadWrite)).AsStreamForRead()))
                {
                    using (var fsWrite = (await di.OpenAsync(FileAccessMode.ReadWrite)).AsStreamForWrite())
                    {
                        try
                        {

                            //写入文件源数据
                            int readCount = 0;
                            byte[] buffer = new byte[BufferSize + 16];
                            while ((readCount = fsRead.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                finishSize += readCount;
                             
                                        DeProgress = finishSize / allSize * 100;
                               


                                if (readCount != buffer.Length)
                                {
                                    byte[] temp = new byte[readCount];
                                    System.Buffer.BlockCopy(buffer, 0, temp, 0, readCount);
                                    byte[] enbyte = Decrypt_Aes(temp, aesAlg);
                                    fsWrite.Write(enbyte, 0, enbyte.Length);
                                }
                                else
                                {
                                    byte[] enbyte = Decrypt_Aes(buffer, aesAlg);

                                    fsWrite.Write(enbyte, 0, enbyte.Length);
                                }

                            }
                            return true;//操作成功
                        }
                        catch (Exception e) {

                    }
                    }
                    //失败后，删除加密的文件
                    try { await di.DeleteAsync(StorageDeleteOption.PermanentDelete); } catch (Exception e) { }
                }
            
            return false ;//未知错误，操作失败
        }


        byte[] Encrypt_Aes(byte[] input, Aes aesAlg)
        {
            byte[] encrypted;

            // Create an encryptor to perform the stream transform.
            ICryptoTransform encryptor = aesAlg.CreateEncryptor();


            encrypted = encryptor.TransformFinalBlock(input, 0, input.Length);


            // Return the encrypted bytes from the memory stream.
            return encrypted;

        }

        byte[] Decrypt_Aes(byte[] cipher, Aes aesAlg)
        {
            // Check arguments.
            //if (plainText == null || plainText.Length <= 0)
            //    throw new ArgumentNullException("plainText");

            byte[] Decrypted;
            // Create an Aes object
            // with the specified key and IV.
            // Create an encryptor to perform the stream transform.
            ICryptoTransform encryptor = aesAlg.CreateDecryptor();
            Decrypted = encryptor.TransformFinalBlock(cipher, 0, cipher.Length);
            return Decrypted;
        }
    }
}

