using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PCSDK.Entity
{
    public class WorkObj
    {
        public WorkObj() { }
        public int Id { get; set; }
        public string Name { get; set; }
        public string PathName { get; set; } = string.Empty;
        public string Mesh { get; set; }
        public string Avatar { get; set; } = string.Empty;
        public string Angle { get; set; }
        public string ForcePolish { get; set; }
        public int IsDeleted { get; set; }

    }
}
