using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
namespace Explorer.Helper
{
    class SearchIndex
    {

        void UpdateIndex(StorageItem si)
        {

       var s2=   si.Path.Split('\\', StringSplitOptions.RemoveEmptyEntries);
            XmlDocument xml = new XmlDocument();

            xml.CreateNode("StorageFile", si.DisplayName, null);
        }
    }
}
