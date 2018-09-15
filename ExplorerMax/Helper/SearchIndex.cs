using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Windows.Storage;
namespace Explorer.Helper
{
    public class SearchIndex
    {

        public XElement PCROOT { get; set; }
        public XElement QA { get; set; }
        XDocument xmlDocument { get; set; }

        public SearchIndex()
        {
            Ini();
        }

        private async void Ini()
        {
            var file = await ApplicationData.Current.LocalFolder.TryGetItemAsync("SearchIndex.xml");
            if (file != null)
            {
                try
                {
                    LoadXml(file as StorageFile);
                }
                catch (Exception)
                {

                    CreateXML();
                }
             
            }
            else
            {
                CreateXML();
            }
        }

        private async void LoadXml(StorageFile file)
        {

          
                try
            {
                using (var s1 = await file.OpenAsync(FileAccessMode.ReadWrite))
                {
                    xmlDocument = XDocument.Load(s1.AsStreamForRead());
                    foreach (XElement item in xmlDocument.Element("Root").Nodes())
                    {
                        if (item.Name.LocalName == "PCRoot")
                        {
                            PCROOT = item;
                        }
                        else if (item.Name.LocalName == "QA")
                        {
                            QA = item;
                        }
                    }
                }
                }
                catch (Exception)
                {

                    CreateXML();
                }
           
     
    
        }

        async void CreateXML()
        {

            var file = await ApplicationData.Current.LocalFolder.CreateFileAsync("SearchIndex.xml",CreationCollisionOption.ReplaceExisting);
            var s1 = await file.OpenAsync(FileAccessMode.ReadWrite);
            XElement x = new XElement("PCRoot");
            XElement Q = new XElement("QA");
            XDocument xDocument = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), new XElement("Root", x, Q));
            xDocument.Save(s1.AsStreamForWrite());
            xmlDocument = xDocument;
            PCROOT = x;
            QA = Q;

        }

        public async void UpdateIndexInFolder(StorageFolder si)
        {
            List<string> itemList = new List<string>();
            //HOW 
            var r = await si.GetItemsAsync();
            var xml = GetToPath(si.Path);
            foreach (var item in r)
            {
                if (item is StorageFolder sfolder)
                {
                    AddFolderIndex(sfolder, xml);
                }
                else if (item is StorageFile sf)
                {
                    await AddFileIndex(sf, xml);
                }
                itemList.Add(item.Name);
            }

            var a = from p in xml.Elements() where !itemList.Contains(p.Attribute("Name").Value) select p;
            foreach (var item in a)
            {
                item.Remove();
            }
            try
            {
                using (var rs = await (await ApplicationData.Current.LocalFolder.CreateFileAsync("SearchIndex.xml", CreationCollisionOption.ReplaceExisting)).OpenStreamForWriteAsync())
                {
                    xmlDocument.Save(rs);
                }
            }
            catch (Exception)
            {

              
            }
           
        }

        XElement GetToPath(string path)
        {
            var fileList = path.Split(new char[] { '\\'}, StringSplitOptions.RemoveEmptyEntries);
            var run = PCROOT;
            foreach (var item in fileList)
            {
                var x = from p in run.Elements() where p.Name == "Folder" && p.Attribute("Name").Value == item select p;
                if (x.Count() > 0)
                {
                    run = x.First();
                }
                else
                {
                    run = AddFolderIndex(item, run);
                }


            }
            return run;
        }

        async Task AddFileIndex(StorageFile sf, XElement Father)
        {
            var a = from p in Father.Elements() where p.Name == "File" && p.Attribute("Name").Value == sf.Name select p;
            var pro = await sf.GetBasicPropertiesAsync();
            if (a.Count() == 0)
            {
                var t = new XElement("File", new XAttribute("Name", sf.Name), new XAttribute("Type", sf.FileType), new XAttribute("DisplayName", sf.DisplayName), new XAttribute("Path", sf.Path), new XAttribute("Size", pro.Size.ToString()));
                Father.Add(t);
            }
            else
            {
                a.First().SetAttributeValue("Size", pro.Size.ToString());

            }

        }


        void AddFolderIndex(StorageFolder sf, XElement Father)
        {
            var a = from p in Father.Elements() where p.Name == "Folder" && p.Attribute("Name").Value == sf.Name select p;

            if (a.Count() == 0)
            {
                var t = new XElement("Folder", new XAttribute("Name", sf.Name), new XAttribute("Type", "Folder"), new XAttribute("DisplayName", sf.DisplayName), new XAttribute("Path", sf.Path));
                Father.Add(t);
            }

        }

        XElement AddFolderIndex(string sf, XElement Father)
        {
            var t = new XElement("Folder", new XAttribute("Name", sf), new XAttribute("Type", "Folder"), new XAttribute("DisplayName", sf) ,new XAttribute("Path", sf));
            Father.Add(t);
            return t;
        }

   public     async Task<List<StorageItem>> Queue(StorageFolder sf, string name)
        {
            var node = GetToPath(sf.Path);

            var x = from p in node.Descendants() where p.Attribute("Name").Value.Contains(name) select p;
            List<StorageItem> si = new List<StorageItem>();
            foreach (var item in x)
            {
                StorageItem storageItem = new StorageItem() { IStorageItem = await StorageFile.GetFileFromPathAsync(item.Attribute("Path").Value), SpecialPath = SpecialPath.ThisPC };
                si.Add(storageItem);
            }
            return si;
        }

    }
}
