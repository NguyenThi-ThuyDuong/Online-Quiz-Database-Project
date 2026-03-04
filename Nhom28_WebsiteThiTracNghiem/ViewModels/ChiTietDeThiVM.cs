using Nhom28_WebsiteThiTracNghiem.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Nhom28_WebsiteThiTracNghiem.ViewModels
{
    public class DapAnVM
    {
        public string DapAnID { get; set; }
        public string NoiDungDapAn { get; set; }
        public bool Dung { get; set; }
    }

    public class CauHoiLamBaiVM
    {
        public string CauHoiID { get; set; }
        public string NoiDung { get; set; }
        public List<DapAnVM> DapAns { get; set; }
    }

    public class ChiTietBaiLamVM
    {
        public string CauHoiID { get; set; }
        public string NoiDungCauHoi { get; set; }
        public string DapAnChon { get; set; }
        public bool DungSai { get; set; }
    }

    public class KetQuaBaiThiVM
    {
        public BAILAM BaiLam { get; set; }
        public decimal Diem { get; set; }
        public List<ChiTietBaiLamVM> ChiTiet { get; set; }
    }
    public class LichThiViewModel
    {
        public string LichThiID { get; set; }
        public string DeThiID { get; set; }
        public string LopID { get; set; }
        public DateTime? NgayThi { get; set; }
        public TimeSpan? GioBatDau { get; set; }
        public TimeSpan? GioKetThuc { get; set; }
        public string HinhThuc { get; set; }
    }
}