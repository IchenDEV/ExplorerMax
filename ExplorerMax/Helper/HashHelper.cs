using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Windows.Storage;

namespace Explorer.Helper
{
    public enum Hash
    {
        MD5, Sha1, sha256, SHA512, SHA384
    }


    public static class HashHelper
    {

        public static async Task<string> GetHash(Hash hash, StorageFile Path)
        {
            string ans="";
            switch (hash)
            {
                case Hash.MD5:
                ans=    await GetMD5(Path);
                    break;
                case Hash.Sha1:
                    ans = await GetSHA1(Path);
                    break;
                case Hash.sha256:
                    ans = await GetSHA256(Path);
                    break;
                case Hash.SHA512:
                    ans = await GetSHA512(Path);
                    break;
                case Hash.SHA384:
                    ans = await GetSHA384(Path);
                    break;
                default:
                    break;
            }
            return ans;

        }


        private static async Task<string> GetSHA1(StorageFile Path)
        {
            try
            {
                var stream = await Path.OpenStreamForReadAsync();
                SHA1 sha1 = new SHA1CryptoServiceProvider();
                byte[] retval = sha1.ComputeHash(stream);
                stream.Close();

                StringBuilder sc = new StringBuilder();
                for (int i = 0; i < retval.Length; i++)
                {
                    sc.Append(retval[i].ToString("x2"));
                }
                return sc.ToString().ToUpper();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return null;
            }
        }

        private static async Task<string> GetSHA256(StorageFile Path)
        {
            try
            {
                var stream = await Path.OpenStreamForReadAsync();
                SHA256 sha256 = new SHA256CryptoServiceProvider();
                byte[] retval = sha256.ComputeHash(stream);
                stream.Close();

                StringBuilder sc = new StringBuilder();
                for (int i = 0; i < retval.Length; i++)
                {
                    sc.Append(retval[i].ToString("x2"));
                }
                return sc.ToString().ToUpper();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return null;
            }
        }

        private static async Task<string> GetSHA512(StorageFile Path)
        {
            try
            {
                var stream = await Path.OpenStreamForReadAsync();
                SHA512 sha512 = new SHA512CryptoServiceProvider();
                byte[] retval = sha512.ComputeHash(stream);
                stream.Close();

                StringBuilder sc = new StringBuilder();
                for (int i = 0; i < retval.Length; i++)
                {
                    sc.Append(retval[i].ToString("x2"));
                }
                return sc.ToString().ToUpper();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return null;
            }
        }

        private static async Task<string> GetSHA384(StorageFile Path)
        {
            try
            {
                var stream = await Path.OpenStreamForReadAsync();
                SHA384 sha384 = new SHA384CryptoServiceProvider();
                byte[] retval = sha384.ComputeHash(stream);
                stream.Close();

                StringBuilder sc = new StringBuilder();
                for (int i = 0; i < retval.Length; i++)
                {
                    sc.Append(retval[i].ToString("x2"));
                }
                return sc.ToString().ToUpper();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return null;
            }
        }

        private static async Task<string> GetMD5(StorageFile Path)
        {
            try
            {
                var stream = await Path.OpenStreamForReadAsync();
                MD5 md5 = new MD5CryptoServiceProvider();
                byte[] retval = md5.ComputeHash(stream);
                stream.Close();

                StringBuilder sc = new StringBuilder();
                for (int i = 0; i < retval.Length; i++)
                {
                    sc.Append(retval[i].ToString("x2"));
                }
                return sc.ToString().ToUpper();
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
                return null;
            }
        }

        private static async Task<string> GetFileSize(StorageFile Path)
        {
            return (await Path.GetBasicPropertiesAsync()).Size.ToString();
        }
    }



}
