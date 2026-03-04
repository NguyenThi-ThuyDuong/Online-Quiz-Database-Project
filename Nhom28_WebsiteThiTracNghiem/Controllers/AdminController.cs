using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;
using Nhom28_WebsiteThiTracNghiem.Models;
using System.Reflection;
namespace Nhom28_WebsiteThiTracNghiem.Controllers
{
   
    public class AdminController : Controller
    {
        QuanLyThiTracNghiemDataContext db = new QuanLyThiTracNghiemDataContext();
        // GET: Admin
        private string CurrentUserID()
        {
            if (Session["UserID"] != null)
            {
                return Session["UserID"].ToString(); // đã lưu MaGV khi đăng nhập
            }

            if (Session["NguoiDungID"] != null)
            {
                int id = (int)Session["NguoiDungID"];
                return db.NGUOIDUNGs
                         .Where(u => u.ID == id)
                         .Select(u => u.UserID) // UserID = MaGV
                         .FirstOrDefault();
            }

            return null;
        }


        public ActionResult TrangChu()
        {
            string gvID = CurrentUserID();
            if (gvID == null)
                return RedirectToAction("Login", "Account");
            // 1. Các thông số tổng quát
            ViewBag.TongMonHoc = db.MONHOCs.Count();
            ViewBag.TongDeThi = db.DETHIs.Count();
            ViewBag.TongHocSinh = db.NGUOIDUNG_PHANQUYENs.Count(x => x.QuyenID == "PQ00003");

            // 2. Lấy dữ liệu cho biểu đồ: Thống kê số đề thi theo tên môn học
            var thongKeMon = db.DETHIs
                               .GroupBy(d => d.MONHOC.TenMonHoc)
                               .Select(g => new {
                                   TenMon = g.Key,
                                   SoLuong = g.Count()
                               }).ToList();

            // Truyền Labels (Tên môn) và Data (Số lượng) xuống View
            ViewBag.ChartLabels = thongKeMon.Select(x => x.TenMon).ToList();
            ViewBag.ChartData = thongKeMon.Select(x => x.SoLuong).ToList();

            // 3. Lấy danh sách Top học sinh
            var topHocSinh = db.SP_Top10HocSinh().ToList();

            return View(topHocSinh);
        }

        public ActionResult QuanLyMonHoc()
        {
            string gvID = CurrentUserID();
            if (gvID == null)
                return RedirectToAction("Login", "Account");
            var listMon = db.MONHOCs.ToList();
            return View(listMon);
        }

        // POST: Thêm môn
        [HttpPost]
        public ActionResult Create(MONHOC model)
        {
            if (ModelState.IsValid)
            {
                db.MONHOCs.InsertOnSubmit(model);
                db.SubmitChanges();
                return RedirectToAction("QuanLyMonHoc");
            }
            return View(model);
        }

        // ACTION 1: HIỂN THỊ DANH SÁCH CÂU HỎI THEO MÔN
        // ---------------------------------------------------------
        public ActionResult DSCauHoiTheoMon(string tenMon)
        {
            string gvID = CurrentUserID();
            if (gvID == null)
                return RedirectToAction("Login", "Account");
            // 1. Lấy danh sách môn học để đổ vào Dropdown
            var listMon = db.MONHOCs.ToList();
            ViewBag.DanhSachMon = listMon;

            // 2. Nếu chưa chọn môn (null), lấy môn đầu tiên trong danh sách
            if (string.IsNullOrEmpty(tenMon) && listMon.Count > 0)
            {
                tenMon = listMon.FirstOrDefault().TenMonHoc;
            }

            // Lưu lại để View biết đang chọn môn nào
            ViewBag.TenMonHienTai = tenMon;

            // 3. TRUY VẤN LINQ (Thay thế cho Stored Procedure)
            var data = (from ch in db.CAUHOIs
                        join mh in db.MONHOCs on ch.MonHocID equals mh.MonHocID

                        // Kỹ thuật LEFT JOIN trong LINQ: join... into... DefaultIfEmpty()
                        join nd in db.NGUOIDUNGs on ch.NguoiTao equals nd.UserID into joinedUser
                        from nd in joinedUser.DefaultIfEmpty()

                            // Điều kiện lọc
                        where mh.TenMonHoc == tenMon

                        // Mapping dữ liệu sang DTO
                        select new CauHoiDTO
                        {
                            CauHoiID = ch.CauHoiID,
                            NoiDung = ch.NoiDung,
                            DoKho = ch.DoKho,
                            TenMonHoc = mh.TenMonHoc,
                            NguoiTao = (nd != null) ? nd.HoTen : "Không xác định"
                        }).ToList();

            return View(data);
        }
        // ---------------------------------------------------------
        // ACTION 2: THÊM CÂU HỎI VÀ ĐÁP ÁN (TRANSACTION)
        // ---------------------------------------------------------
        [HttpPost]
        [ValidateInput(false)]
        public ActionResult Create(string MonHocID, string NoiDung, string DoKho, string DA1, string DA2, string DA3, string DA4, int DapAnDungIndex)
        {
            try
            {
                // TẠO CÂU HỎI
                var cauHoi = new CAUHOI();
                cauHoi.MonHocID = MonHocID;
                cauHoi.NoiDung = NoiDung;
                cauHoi.DoKho = DoKho;
                cauHoi.NguoiTao = "ND00002";
                cauHoi.NgayTao = DateTime.Now;


                db.CAUHOIs.InsertOnSubmit(cauHoi);
                db.SubmitChanges();


                db.Refresh(System.Data.Linq.RefreshMode.OverwriteCurrentValues, cauHoi);
                string maCauHoiMoi = cauHoi.CauHoiID;

                var listDapAn = new List<DAPAN>();
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA1, Dung = (DapAnDungIndex == 1) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA2, Dung = (DapAnDungIndex == 2) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA3, Dung = (DapAnDungIndex == 3) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA4, Dung = (DapAnDungIndex == 4) });


                db.DAPANs.InsertAllOnSubmit(listDapAn);
                db.SubmitChanges();

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi: " + ex.Message;
                ViewBag.DanhSachMon = db.MONHOCs.ToList();
                return RedirectToAction("DSCauHoiTheoMon");
            }
        }
        // GET: Xem chi tiết câu hỏi và đáp án
        public ActionResult XemChiTiet(string id)
        {

            if (string.IsNullOrEmpty(id))
            {
                return RedirectToAction("DSCauHoiTheoMon");
            }

            var cauHoi = (from ch in db.CAUHOIs
                          join mh in db.MONHOCs on ch.MonHocID equals mh.MonHocID
                          join nd in db.NGUOIDUNGs on ch.NguoiTao equals nd.UserID into tempUser
                          from nd in tempUser.DefaultIfEmpty()
                          where ch.CauHoiID == id
                          select new CauHoiDTO
                          {
                              CauHoiID = ch.CauHoiID,
                              NoiDung = ch.NoiDung,
                              DoKho = ch.DoKho,
                              TenMonHoc = mh.TenMonHoc,
                              NguoiTao = (nd != null) ? nd.HoTen : "Không xác định"
                          }).FirstOrDefault();

            if (cauHoi == null)
            {
                return HttpNotFound();
            }
            cauHoi.DSDapAn = db.DAPANs.Where(da => da.CauHoiID == id).ToList();
            return View(cauHoi);
        }

        // ---------------------------------------------------------
        //ACTION XÓA CÂU HỎI
        // ---------------------------------------------------------
        [HttpPost]
        public ActionResult Delete(string id)
        {
            try
            {
                var cauHoi = db.CAUHOIs.SingleOrDefault(x => x.CauHoiID == id);

                if (cauHoi == null)
                {
                    TempData["Loi"] = "Không tìm thấy câu hỏi!";
                    return RedirectToAction("DSCauHoiTheoMon", "Admin");
                }

                // Lấy tên môn để lát quay về đúng trang danh sách
                var tenMon = db.MONHOCs.FirstOrDefault(m => m.MonHocID == cauHoi.MonHocID)?.TenMonHoc ?? "";

                // XÓA ĐÁP ÁN TRƯỚC ---
                var dsDapAn = db.DAPANs.Where(x => x.CauHoiID == id).ToList();

                if (dsDapAn.Count > 0)
                {
                    db.DAPANs.DeleteAllOnSubmit(dsDapAn);
                    db.SubmitChanges();
                }

                // --- XÓA CÂU HỎI ---
                db.CAUHOIs.DeleteOnSubmit(cauHoi);
                db.SubmitChanges();

                TempData["ThongBao"] = "Xóa câu hỏi thành công!";
                return RedirectToAction("DSCauHoiTheoMon", "Admin", new { tenMon = tenMon });
            }
            catch (Exception ex)
            {
                TempData["Loi"] = "Không thể xóa! Câu hỏi này đã được sử dụng trong Đề thi hoặc Bài làm.";
                return RedirectToAction("DSCauHoiTheoMon", "Admin", new { tenMon = "" });
            }
        }

        // ---------------------------------------------------------
        // ACTION SỬA (GET) - Hiển thị form
        // ---------------------------------------------------------
        public ActionResult SuaDapAn(string id)
        {
            if (string.IsNullOrEmpty(id)) return RedirectToAction("DSCauHoiTheoMon");

            // Lấy thông tin câu hỏi
            var cauHoi = db.CAUHOIs.SingleOrDefault(x => x.CauHoiID == id);
            if (cauHoi == null) return HttpNotFound();

            // Lấy danh sách đáp án
            var dsDapAn = db.DAPANs.Where(x => x.CauHoiID == id).ToList();

            // Truyền dữ liệu sang View
            ViewBag.ListDapAn = dsDapAn;

            // Lấy tên môn học để hiển thị (cho đẹp, k dùng để sửa)
            var monHoc = db.MONHOCs.FirstOrDefault(m => m.MonHocID == cauHoi.MonHocID);
            ViewBag.TenMonHoc = monHoc != null ? monHoc.TenMonHoc : "";

            return View(cauHoi);
        }

        // ---------------------------------------------------------
        // 2. ACTION SỬA (POST) - Chỉ Lưu Đáp Án
        // ---------------------------------------------------------
        [HttpPost]
        [ValidateInput(false)]
        public ActionResult SuaDapAn(string CauHoiID, string[] DapAnText, string[] DapAnID, int DapAnDungIndex)
        {
            try
            {

                for (int i = 0; i < DapAnID.Length; i++)
                {
                    string idDapAn = DapAnID[i]; // Lấy ID đáp án (String)

                    var dapAnRow = db.DAPANs.SingleOrDefault(d => d.DapAnID == idDapAn);

                    if (dapAnRow != null)
                    {
                        // Cập nhật nội dung đáp án mới
                        dapAnRow.NoiDungDapAn = DapAnText[i];

                        // Cập nhật trạng thái Đúng/Sai (Radio button chọn cái nào thì cái đó đúng)
                        dapAnRow.Dung = (i == DapAnDungIndex);
                    }
                }
                db.SubmitChanges();

                // Gán thông báo thành công để hiển thị bên trang Chi tiết
                TempData["ThongBao"] = "Cập nhật đáp án thành công!";

                // Quay về trang Xem Chi Tiết với nội dung mới
                return RedirectToAction("XemChiTiet", new { id = CauHoiID });
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi cập nhật: " + ex.Message;

                // Load lại dữ liệu để tránh lỗi View nếu update thất bại
                var cauHoi = db.CAUHOIs.SingleOrDefault(x => x.CauHoiID == CauHoiID);
                ViewBag.ListDapAn = db.DAPANs.Where(x => x.CauHoiID == CauHoiID).ToList();
                return View(cauHoi);
            }
        }

        [HttpPost]
        [ValidateInput(false)]
        public ActionResult TaoCauHoi(string MonHocID, string NoiDung, string DoKho, string DA1, string DA2, string DA3, string DA4, int DapAnDungIndex)
        {
            try
            {

                string maNguoiTao = "";

                if (Session["NguoiDungID"] != null)
                {

                    int idDangNhap = int.Parse(Session["NguoiDungID"].ToString());


                    var userLog = db.NGUOIDUNGs.SingleOrDefault(u => u.ID == idDangNhap);

                    if (userLog != null)
                    {

                        maNguoiTao = userLog.UserID;
                    }
                }


                if (string.IsNullOrEmpty(maNguoiTao))
                {
                    maNguoiTao = db.NGUOIDUNGs.FirstOrDefault()?.UserID ?? "ND00001";
                }


                var cauHoi = new CAUHOI();
                cauHoi.MonHocID = MonHocID;
                cauHoi.NoiDung = NoiDung;
                cauHoi.DoKho = DoKho;
                cauHoi.NguoiTao = maNguoiTao;
                cauHoi.NgayTao = DateTime.Now;

                db.CAUHOIs.InsertOnSubmit(cauHoi);
                db.SubmitChanges();
                db.Refresh(System.Data.Linq.RefreshMode.OverwriteCurrentValues, cauHoi);
                string maCauHoiMoi = cauHoi.CauHoiID;

                var listDapAn = new List<DAPAN>();
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA1, Dung = (DapAnDungIndex == 1) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA2, Dung = (DapAnDungIndex == 2) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA3, Dung = (DapAnDungIndex == 3) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA4, Dung = (DapAnDungIndex == 4) });

                db.DAPANs.InsertAllOnSubmit(listDapAn);
                db.SubmitChanges();

                var monHoc = db.MONHOCs.SingleOrDefault(m => m.MonHocID == MonHocID);
                string tenMon = (monHoc != null) ? monHoc.TenMonHoc : "";

                TempData["ThongBao"] = "Thêm câu hỏi mới thành công!";
                return RedirectToAction("DSCauHoiTheoMon", "Admin", new { tenMon = tenMon });
            }
            catch (Exception ex)
            {
                TempData["Loi"] = "Lỗi khi thêm: " + ex.Message;

                // Cố gắng quay về đúng trang danh sách
                var monHoc = db.MONHOCs.SingleOrDefault(m => m.MonHocID == MonHocID);
                string tenMon = (monHoc != null) ? monHoc.TenMonHoc : "";
                return RedirectToAction("DSCauHoiTheoMon", "Admin", new { tenMon = tenMon });
            }
        }


        // =========================================================
        // QUẢN LÝ LỚP HỌC
        // =========================================================
        public ActionResult QuanLyLopHoc()
        {
            string gvID = CurrentUserID();
            if (gvID == null)
                return RedirectToAction("Login", "Account");
            var data = (from l in db.LOPs
                        join m in db.MONHOCs on l.MonHocID equals m.MonHocID
                        join u in db.NGUOIDUNGs on l.GiaoVien equals u.UserID
                        select new LopHocDTO
                        {
                            LopID = l.LopID,
                            TenLop = l.TenLop,
                            TenMonHoc = m.TenMonHoc,
                            TenGiaoVien = u.HoTen,
                            NienKhoa = l.NienKhoa
                        }).ToList();

            return View(data);
        }

        public ActionResult ChiTietLopHoc(string id)
        {
            if (string.IsNullOrEmpty(id)) return RedirectToAction("QuanLyLopHoc");

           
            var lop = db.LOPs.SingleOrDefault(l => l.LopID == id);
            ViewBag.TenLop = lop != null ? lop.TenLop : "";

            // Gọi Stored Procedure: SP_LayBaiLamTheoLop
            string query = "EXEC SP_LayBaiLamTheoLop @LopID = {0}";
            var data = db.ExecuteQuery<BaiLamDTO>(query, id).ToList();

            return View(data);
        }
         [HttpPost]
    public JsonResult GetTomTatKetQua(string id)
            {
                try
                {
                  
                    string query = "SELECT * FROM BAILAM WHERE BaiLamID = {0}";
                    var baiLam = db.ExecuteQuery<BaiLamDTO>(query, id).FirstOrDefault();

                    if (baiLam == null)
                    {
                        return Json(new { code = 404, msg = "Không tìm thấy bài làm" });
                    }

                    double diemSo = (double)(baiLam.Diem ?? 0);
                    int tongCauHoi = 20; 
                    int soCauDung = (int)((diemSo / 10.0) * tongCauHoi);
                    int soCauSai = tongCauHoi - soCauDung;

                    return Json(new
                    {
                        code = 200,
                        hoTen = baiLam.HoTen,
                        diem = diemSo,
                        dung = soCauDung,
                        sai = soCauSai,
                        ngayNop = baiLam.ThoiGianNop.HasValue ? baiLam.ThoiGianNop.Value.ToString("dd/MM/yyyy HH:mm") : "--"
                    });
                }
                catch (Exception ex)
                {
                    return Json(new { code = 500, msg = ex.Message });
                }
            }
        public ActionResult QuanLyDeThi()
        {
            string gvID = CurrentUserID();
            if (gvID == null)
                return RedirectToAction("Login", "Account");
            var data = (from dt in db.DETHIs
                        join m in db.MONHOCs on dt.MonHocID equals m.MonHocID
                        join u in db.NGUOIDUNGs on dt.NguoiTao equals u.UserID
                        orderby dt.NgayTao descending 
                        select new DeThiDTO
                        {
                            DeThiID = dt.DeThiID,
                            TenDe = dt.TenDe,
                            TenMonHoc = m.TenMonHoc,
                            NguoiTao = u.HoTen,
                            ThoiGian = dt.ThoiGian,
                            TongSoCau = dt.TongSoCau,
                            NgayTao = dt.NgayTao
                        }).ToList();

            return View(data);
        }


        public ActionResult BaoCaoThongKe(string monHocId) 
        {
            string gvID = CurrentUserID();
            if (gvID == null)
                return RedirectToAction("Login", "Account");
            BaoCaoDTO model = new BaoCaoDTO();
            var dsMon = db.ExecuteQuery<MONHOC>("SELECT * FROM MONHOC").ToList();
            ViewBag.DanhSachMonHoc = new SelectList(dsMon, "MonHocID", "TenMonHoc", monHocId);
            var monDangChon = dsMon.FirstOrDefault(m => m.MonHocID.Trim() == (monHocId ?? "").Trim());
            ViewBag.CurrentMon = monDangChon != null ? monDangChon.TenMonHoc : null;

            // 2. QUERY CƠ BẢN (Mặc định toàn trường)
            string sqlHocSinh = "SELECT COUNT(*) FROM NGUOIDUNG WHERE UserID LIKE 'HS%'";
            string sqlDeThi = "SELECT COUNT(*) FROM DETHI";
            string sqlBaiLam = "SELECT COUNT(*) FROM BAILAM";
            string sqlDiem = "SELECT Diem FROM BAILAM";

            // Query Top học sinh
            string sqlTop = @"
        SELECT TOP 5 
            CAST(BL.BaiLamID AS VARCHAR(20)) AS BaiLamID, 
            ND.HoTen, 
            CAST(BL.DeThiID AS VARCHAR(20)) AS DeThiID,
            BL.Diem, 
            BL.ThoiGianNop
        FROM BAILAM BL
        JOIN NGUOIDUNG ND ON BL.UserID = ND.UserID
        JOIN DETHI DT ON BL.DeThiID = DT.DeThiID
        WHERE 1=1 ";

            // 3. ÁP DỤNG BỘ LỌC 
            if (!string.IsNullOrEmpty(monHocId))
            {
                string cond = $" AND RTRIM(DT.MonHocID) = '{monHocId.Trim()}'";

                sqlDeThi = $"SELECT COUNT(*) FROM DETHI DT WHERE RTRIM(DT.MonHocID) = '{monHocId.Trim()}'";

                sqlBaiLam = $"SELECT COUNT(*) FROM BAILAM BL JOIN DETHI DT ON BL.DeThiID = DT.DeThiID WHERE 1=1 {cond}";

                sqlDiem = $"SELECT BL.Diem FROM BAILAM BL JOIN DETHI DT ON BL.DeThiID = DT.DeThiID WHERE 1=1 {cond}";

                sqlHocSinh = $"SELECT COUNT(DISTINCT BL.UserID) FROM BAILAM BL JOIN DETHI DT ON BL.DeThiID = DT.DeThiID WHERE 1=1 {cond}";

                sqlTop += cond;
            }

            // Sắp xếp Top 5
            sqlTop += " ORDER BY BL.Diem DESC";

            // 4. THỰC THI VÀ GÁN DỮ LIỆU
            try
            {
                model.TongSoHocSinh = db.ExecuteQuery<int>(sqlHocSinh).SingleOrDefault();
                model.TongSoDeThi = db.ExecuteQuery<int>(sqlDeThi).SingleOrDefault();
                model.TongSoBaiLam = db.ExecuteQuery<int>(sqlBaiLam).SingleOrDefault();

                var tatCaDiem = db.ExecuteQuery<decimal?>(sqlDiem).ToList();
                int yeu = 0, trungBinh = 0, kha = 0, gioi = 0, xuatSac = 0;

                foreach (var d in tatCaDiem)
                {
                    double diem = (double)(d ?? 0);
                    if (diem < 5) yeu++;
                    else if (diem < 6.5) trungBinh++;
                    else if (diem < 8) kha++;
                    else if (diem < 9) gioi++;
                    else xuatSac++;
                }
                model.PhoDiem = new int[] { yeu, trungBinh, kha, gioi, xuatSac };
                model.TopHocSinh = db.ExecuteQuery<BaiLamDTO>(sqlTop).ToList();
            }
            catch
            {
                model.TopHocSinh = new List<BaiLamDTO>();
                model.PhoDiem = new int[] { 0, 0, 0, 0, 0 };
            }

            return View(model);
        }
        // 1. DANH SÁCH LỊCH THI
        // =========================
        // QUẢN LÝ LỊCH THI
        // =========================
        public ActionResult QuanLyLichThi()
        {
            string gvID = CurrentUserID();
            if (gvID == null)
                return RedirectToAction("Login", "Account");
            var list = (from lt in db.LICHTHIs
                        join dt in db.DETHIs on lt.DeThiID equals dt.DeThiID
                        join l in db.LOPs on lt.LopID equals l.LopID
                        select new LichThiDTO
                        {
                            ID = lt.ID,
                            LichThiID = lt.LichThiID,
                            DeThiID = dt.DeThiID,
                            TenDe = dt.TenDe,
                            LopID = l.LopID,
                            TenLop = l.TenLop,
                            NgayThi = lt.NgayThi,
                            GioBatDau = lt.GioBatDau,
                            GioKetThuc = lt.GioKetThuc,
                            HinhThuc = lt.HinhThuc
                        }).OrderByDescending(x => x.NgayThi).ToList();

           

            ViewBag.DSDeThi = new SelectList(db.DETHIs, "DeThiID", "TenDe");
            ViewBag.DSLop = new SelectList(db.LOPs, "LopID", "TenLop");

            return View(list);
        }

        // =========================
        // THÊM LỊCH THI
        // =========================
        [HttpPost]
        public ActionResult ThemLichThi(string deThiID, string lopID, DateTime ngayThi, TimeSpan gioBatDau, TimeSpan gioKetThuc, string hinhThuc)
        {
            try
            {
                // Tạo LichThiID tự động
                int maxID = db.LICHTHIs.Any() ? db.LICHTHIs.Count() + 1 : 1;
                string newID = "LT" + maxID.ToString("D5");

                var lichThi = new LICHTHI
                {
                    LichThiID = newID,
                    DeThiID = deThiID,
                    LopID = lopID,
                    NgayThi = ngayThi,
                    GioBatDau = gioBatDau,
                    GioKetThuc = gioKetThuc,
                    HinhThuc = hinhThuc
                };

                db.LICHTHIs.InsertOnSubmit(lichThi);
                db.SubmitChanges();

                TempData["ThongBao"] = "Thêm lịch thi thành công!";
            }
            catch (Exception ex)
            {
                TempData["Loi"] = "Lỗi khi thêm lịch thi: " + ex.Message;
            }

            return RedirectToAction("QuanLyLichThi");
        }

        // =========================
        // LẤY CHI TIẾT LỊCH THI (AJAX)
        // =========================
        [HttpGet]
        public JsonResult GetChiTietLichThi(int id)
        {
            var lt = db.LICHTHIs.FirstOrDefault(x => x.ID == id);
            if (lt == null) return Json(new { code = 404, msg = "Không tìm thấy" }, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                code = 200,
                id = lt.ID,
                deThiID = lt.DeThiID,
                lopID = lt.LopID,
                ngayThi = lt.NgayThi?.ToString("yyyy-MM-dd"),
                gioBatDau = lt.GioBatDau?.ToString(@"hh\:mm"),
                gioKetThuc = lt.GioKetThuc?.ToString(@"hh\:mm"),
                hinhThuc = lt.HinhThuc
            }, JsonRequestBehavior.AllowGet);
        }

        // =========================
        // SỬA LỊCH THI
        // =========================
        [HttpPost]
        public ActionResult SuaLichThi(int id, DateTime ngayThi, string gioBatDau, string gioKetThuc, string hinhThuc)
        {
            try
            {
                var lt = db.LICHTHIs.FirstOrDefault(x => x.ID == id);
                if (lt != null)
                {
                    lt.NgayThi = ngayThi;

                    // Parse giờ chính xác, định dạng HH:mm
                    lt.GioBatDau = TimeSpan.ParseExact(gioBatDau, @"hh\:mm", null);
                    lt.GioKetThuc = TimeSpan.ParseExact(gioKetThuc, @"hh\:mm", null);

                    lt.HinhThuc = hinhThuc;
                    db.SubmitChanges();
                    TempData["ThongBao"] = "Cập nhật lịch thi thành công!";
                }
                else
                {
                    TempData["Loi"] = "Không tìm thấy lịch thi!";
                }
            }
            catch (Exception ex)
            {
                TempData["Loi"] = "Lỗi khi cập nhật: " + ex.Message;
            }

            return RedirectToAction("QuanLyLichThi");
        }



        // =========================
        // XÓA LỊCH THI
        // =========================
    
        [HttpPost]
        public ActionResult XoaLichThi(int id)
        {
            try
            {
                var lt = db.LICHTHIs.FirstOrDefault(x => x.ID == id);
                if (lt != null)
                {
                    db.LICHTHIs.DeleteOnSubmit(lt);
                    db.SubmitChanges();
                    TempData["ThongBao"] = "Xóa lịch thi thành công!";
                }
                else
                {
                    TempData["Loi"] = "Không tìm thấy lịch thi!";
                }
            }
            catch (Exception ex)
            {
                TempData["Loi"] = "Lỗi khi xóa: " + ex.Message;
            }

            return RedirectToAction("QuanLyLichThi");
        }



    }
}

