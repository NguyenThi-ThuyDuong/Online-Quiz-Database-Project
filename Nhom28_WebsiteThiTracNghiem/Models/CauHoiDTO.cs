using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Nhom28_WebsiteThiTracNghiem.Models
{
    public class CauHoiDTO
    {
        public string CauHoiID { get; set; }
        public string NoiDung { get; set; }
        public string DoKho { get; set; }
        public string TenMonHoc { get; set; }
        public string NguoiTao { get; set; }
        public List<DAPAN> DSDapAn { get; set; }
    }
}