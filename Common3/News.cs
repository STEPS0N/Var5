using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common3
{
    public class News
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public DateTime Date { get; set; }
        public string Src { get; set; }
        public string SrcImg { get; set; }
        public News(string name, string description, DateTime date, string src, string srcImg)
        {
            Name = name;
            Description = description;
            Date = date;
            Src = src;
            SrcImg = srcImg;
        }
    }
}
