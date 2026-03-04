using Nhom28_WebsiteThiTracNghiem.Models;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Xml.Linq;

namespace Nhom28_WebsiteThiTracNghiem.Controllers
{
    public class GiaoVienController : Controller
    {
        QuanLyThiTracNghiemDataContext db = new QuanLyThiTracNghiemDataContext();

        // =========================
        // HELPER: Lấy mã giáo viên hiện tại
        // =========================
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

        // =========================
        // DASHBOARD
        // =========================
        public ActionResult TrangChu()
        {
            string gvID = CurrentUserID();
            if (gvID == null)
                return RedirectToAction("Login", "Account");

            // 1. Thống kê số lượng (Chỉ tính những gì giáo viên này tạo)
            // Đếm số môn học mà giáo viên này có câu hỏi hoặc đề thi trong đó
            ViewBag.TongMonHoc = db.CAUHOIs.Where(x => x.NguoiTao == gvID)
                                   .Select(x => x.MonHocID).Distinct().Count();

            // Đếm tổng số câu hỏi giáo viên đã soạn
            ViewBag.TongCauHoi = db.CAUHOIs.Count(x => x.NguoiTao == gvID);

            // Đếm tổng số đề thi giáo viên đã tạo
            ViewBag.TongDeThi = db.DETHIs.Count(x => x.NguoiTao == gvID);

            // 2. Dữ liệu biểu đồ: Phân bổ câu hỏi theo môn của GV này
            var thongKeCauHoi = db.CAUHOIs
                               .Where(x => x.NguoiTao == gvID)
                               .GroupBy(d => d.MONHOC.TenMonHoc)
                               .Select(g => new {
                                   TenMon = g.Key,
                                   SoLuong = g.Count()
                               }).ToList();

            ViewBag.ChartLabels = thongKeCauHoi.Select(x => x.TenMon).ToList();
            ViewBag.ChartData = thongKeCauHoi.Select(x => x.SoLuong).ToList();

            // 3. Lấy Top 10 học sinh có điểm cao nhất trong các đề thi của GV này
            // Lưu ý: Nếu không có SP riêng cho GV, ta dùng LINQ trực tiếp
            var topHocSinh = (from bl in db.BAILAMs
                              join dt in db.DETHIs on bl.DeThiID equals dt.DeThiID
                              join nd in db.NGUOIDUNGs on bl.UserID equals nd.UserID
                              where dt.NguoiTao == gvID
                              orderby bl.Diem descending
                              select new TopHocSinhGiaoVienViewModel // Tạo class này hoặc dùng SP
                              {
                                  HoTen = nd.HoTen,
                                  UserID = nd.UserID,
                                  TenDe = dt.TenDe,
                                  Diem = bl.Diem
                              }).Take(10).ToList();

            return View(topHocSinh);
        }

        public ActionResult DSCauHoiTheoMon(string tenMon)
        {

            string giaoVienID = CurrentUserID();
            if (giaoVienID == null) return RedirectToAction("Login", "Account");

            //// Lấy UserID của giáo viên đang đăng nhập
            //string giaoVienID = Session["UserID"]?.ToString();

            ////kt lại phần phân quyền để cái này thì luôn về trang login
            //if (string.IsNullOrEmpty(giaoVienID))
            //{
            //    // Xử lý chưa đăng nhập/ Session hết hạn
            //    return RedirectToAction("Login", "Account");
            //}

            //if (string.IsNullOrEmpty(giaoVienID))
            //{
            //    giaoVienID = "ND00002"; // Thay bằng UserID của một GV mẫu
            //}
            // ---------------------------------------------------

            // 1. Lấy danh sách MÔN HỌC MÀ GIÁO VIÊN PHỤ TRÁCH (từ bảng LOP)
            var listMon = (from mh in db.MONHOCs
                           join lop in db.LOPs on mh.MonHocID equals lop.MonHocID
                           where lop.GiaoVien == giaoVienID
                           select mh)
                          .Distinct() // Chỉ lấy duy nhất các môn học
                          .ToList();

            ViewBag.DanhSachMon = listMon;
            ViewBag.GiaoVienID = giaoVienID; // Dùng cho việc tạo/xóa câu hỏi

            // 2. Nếu chưa chọn môn, lấy môn đầu tiên trong danh sách phụ trách
            if (string.IsNullOrEmpty(tenMon) && listMon.Count > 0)
            {
                tenMon = listMon.FirstOrDefault().TenMonHoc;
            }

            // Lưu lại để View biết đang chọn môn nào
            ViewBag.TenMonHienTai = tenMon;

            // 3. TRUY VẤN LINQ: Lấy câu hỏi theo MÔN và lọc theo NGƯỜI TẠO (là giáo viên hiện tại)
            var data = (from ch in db.CAUHOIs
                        join mh in db.MONHOCs on ch.MonHocID equals mh.MonHocID

                        // LEFT JOIN lấy thông tin người tạo
                        join nd in db.NGUOIDUNGs on ch.NguoiTao equals nd.UserID into joinedUser
                        from nd in joinedUser.DefaultIfEmpty()

                            // Điều kiện lọc: chỉ lấy câu hỏi thuộc môn đang chọn VÀ do chính giáo viên này tạo
                        where mh.TenMonHoc == tenMon && ch.NguoiTao == giaoVienID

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
            // Lấy UserID của giáo viên đang đăng nhập từ Session
            string giaoVienID = CurrentUserID();

            if (string.IsNullOrEmpty(giaoVienID))
            {
                // TẠM THỜI GÁN CỨNG CHO MỤC ĐÍCH PHÁT TRIỂN/KIỂM THỬ
                giaoVienID = "ND00002"; // Thay bằng UserID hợp lệ của một Giáo viên mẫu
                                        // LƯU Ý: KHỐI NÀY PHẢI ĐƯỢC XÓA TRƯỚC KHI TRIỂN KHAI MÔI TRƯỜNG THỰC
            }
            //if (string.IsNullOrEmpty(giaoVienID))
            //{
            //    // Xử lý bảo mật: Nếu Session mất, chuyển hướng về Login
            //    TempData["Loi"] = "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.";
            //    return RedirectToAction("Login", "Account");
            //}

            try
            {
                // 1. TẠO CÂU HỎI
                var cauHoi = new CAUHOI();
                cauHoi.MonHocID = MonHocID;
                cauHoi.NoiDung = NoiDung;
                cauHoi.DoKho = DoKho;

                // GÁN NGƯỜI TẠO BẰNG USERID ĐỘNG CỦA GIÁO VIÊN
                cauHoi.NguoiTao = giaoVienID;

                cauHoi.NgayTao = DateTime.Now;


                db.CAUHOIs.InsertOnSubmit(cauHoi);
                db.SubmitChanges();


                db.Refresh(System.Data.Linq.RefreshMode.OverwriteCurrentValues, cauHoi);
                string maCauHoiMoi = cauHoi.CauHoiID;

                // 2. TẠO ĐÁP ÁN
                var listDapAn = new List<DAPAN>();
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA1, Dung = (DapAnDungIndex == 1) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA2, Dung = (DapAnDungIndex == 2) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA3, Dung = (DapAnDungIndex == 3) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA4, Dung = (DapAnDungIndex == 4) });


                db.DAPANs.InsertAllOnSubmit(listDapAn);
                db.SubmitChanges();

                TempData["ThongBao"] = "Tạo câu hỏi thành công!";

                // Chuyển hướng về DSCauHoiTheoMon trong GiaoVien Controller
                return RedirectToAction("DSCauHoiTheoMon", new { tenMon = db.MONHOCs.FirstOrDefault(m => m.MonHocID == MonHocID)?.TenMonHoc });
            }
            catch (Exception ex)
            {
                // Bắt lỗi và hiển thị lại trang danh sách (GiaoVien Controller)
                TempData["Loi"] = "Lỗi khi tạo câu hỏi: " + ex.Message;

                // Để tránh lỗi ViewBag.DanhSachMon khi Redirect, dùng TempData hoặc Redirect
                return RedirectToAction("DSCauHoiTheoMon");
            }
        }
        // GET: Xem chi tiết câu hỏi và đáp án
        public ActionResult XemChiTiet(string id)
        {
            // Lấy UserID của giáo viên đang đăng nhập
            string giaoVienID = CurrentUserID();

            if (string.IsNullOrEmpty(giaoVienID))
            {
                // Xử lý bảo mật: Nếu Session mất, chuyển hướng về Login
                TempData["Loi"] = "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrEmpty(id))
            {
                return RedirectToAction("DSCauHoiTheoMon");
            }

            // 1. Truy vấn chi tiết câu hỏi và thông tin liên quan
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
                              NguoiTao = (nd != null) ? nd.HoTen : "Không xác định",
                              //MaNguoiTao = ch.NguoiTao // Thêm mã người tạo để kiểm tra bảo mật
                          }).FirstOrDefault();

            if (cauHoi == null)
            {
                TempData["Loi"] = "Không tìm thấy câu hỏi này.";
                return RedirectToAction("DSCauHoiTheoMon");
            }

            //// 2. KIỂM TRA BẢO MẬT: Đảm bảo Giáo viên là người tạo câu hỏi này
            //if (cauHoi.MaNguoiTao != giaoVienID)
            //{
            //    TempData["Loi"] = "Bạn không có quyền truy cập vào câu hỏi này.";
            //    return RedirectToAction("DSCauHoiTheoMon");
            //}

            // 3. Lấy danh sách đáp án
            cauHoi.DSDapAn = db.DAPANs.Where(da => da.CauHoiID == id).ToList();

            return View(cauHoi);
        }

        // ---------------------------------------------------------
        //ACTION XÓA CÂU HỎI
        // ---------------------------------------------------------
        [HttpPost]
        public ActionResult Delete(string id)
        {
            // 1. Lấy UserID của giáo viên đang đăng nhập
            string giaoVienID = CurrentUserID();

            if (string.IsNullOrEmpty(giaoVienID))
            {
                // Xử lý bảo mật: Nếu Session mất, chuyển hướng về Login
                TempData["Loi"] = "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Account");
            }

            // Lấy tên Controller hiện tại để dùng cho Redirect
            string controllerName = "GiaoVien"; // Giả định Action này nằm trong GiaoVienController

            try
            {
                var cauHoi = db.CAUHOIs.SingleOrDefault(x => x.CauHoiID == id);

                if (cauHoi == null)
                {
                    TempData["Loi"] = "Không tìm thấy câu hỏi!";
                    return RedirectToAction("DSCauHoiTheoMon", controllerName);
                }

                // 2. KIỂM TRA BẢO MẬT: Chỉ người tạo mới được xóa
                if (cauHoi.NguoiTao != giaoVienID)
                {
                    TempData["Loi"] = "Bạn không có quyền xóa câu hỏi này vì bạn không phải người tạo.";
                    return RedirectToAction("DSCauHoiTheoMon", controllerName);
                }

                // Lấy tên môn để lát quay về đúng trang danh sách
                var tenMon = db.MONHOCs.FirstOrDefault(m => m.MonHocID == cauHoi.MonHocID)?.TenMonHoc ?? "";

                // 3. XÓA ĐÁP ÁN TRƯỚC (Bắt buộc do Foreign Key)
                var dsDapAn = db.DAPANs.Where(x => x.CauHoiID == id).ToList();

                if (dsDapAn.Count > 0)
                {
                    db.DAPANs.DeleteAllOnSubmit(dsDapAn);
                    db.SubmitChanges();
                }

                // 4. XÓA CÂU HỎI
                db.CAUHOIs.DeleteOnSubmit(cauHoi);
                db.SubmitChanges();

                TempData["ThongBao"] = "Xóa câu hỏi thành công!";
                return RedirectToAction("DSCauHoiTheoMon", controllerName, new { tenMon = tenMon });
            }
            catch (Exception)
            {
                // Ngoại lệ xảy ra nếu câu hỏi đã được liên kết với CHITIET_DETHI
                TempData["Loi"] = "Không thể xóa! Câu hỏi này đã được sử dụng trong Đề thi.";
                // Thử lấy lại tên môn nếu có lỗi
                string tenMonLoi = "";
                try
                {
                    var cauHoiLoi = db.CAUHOIs.SingleOrDefault(x => x.CauHoiID == id);
                    if (cauHoiLoi != null)
                    {
                        tenMonLoi = db.MONHOCs.FirstOrDefault(m => m.MonHocID == cauHoiLoi.MonHocID)?.TenMonHoc ?? "";
                    }
                }
                catch { /* Bỏ qua lỗi phụ */ }

                return RedirectToAction("DSCauHoiTheoMon", controllerName, new { tenMon = tenMonLoi });
            }
        }

        // ---------------------------------------------------------
        // ACTION SỬA (GET) - Hiển thị form (CHO GIÁO VIÊN)
        // ---------------------------------------------------------
        public ActionResult SuaDapAn(string id)
        {
            // Lấy UserID của giáo viên đang đăng nhập
            string giaoVienID = CurrentUserID();
            string controllerName = "GiaoVien";

            if (string.IsNullOrEmpty(giaoVienID))
            {
                // Xử lý bảo mật 1: Kiểm tra trạng thái đăng nhập
                TempData["Loi"] = "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrEmpty(id))
            {
                return RedirectToAction("DSCauHoiTheoMon", controllerName);
            }

            // 1. Lấy thông tin câu hỏi
            var cauHoi = db.CAUHOIs.SingleOrDefault(x => x.CauHoiID == id);

            if (cauHoi == null)
            {
                TempData["Loi"] = "Không tìm thấy câu hỏi này.";
                return RedirectToAction("DSCauHoiTheoMon", controllerName);
            }

            // 2. KIỂM TRA BẢO MẬT 2: Đảm bảo Giáo viên là người tạo câu hỏi này
            if (cauHoi.NguoiTao != giaoVienID)
            {
                TempData["Loi"] = "Bạn không có quyền sửa câu hỏi này vì bạn không phải người tạo.";
                return RedirectToAction("DSCauHoiTheoMon", controllerName);
            }

            // 3. Lấy danh sách đáp án
            // Nên OrderBy theo DapAnID hoặc thứ tự nào đó để đảm bảo đáp án A, B, C, D luôn đúng vị trí
            var dsDapAn = db.DAPANs.Where(x => x.CauHoiID == id).OrderBy(x => x.DapAnID).ToList();

            // 4. Truyền dữ liệu sang View
            ViewBag.ListDapAn = dsDapAn;

            // Lấy tên môn học để hiển thị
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
            // Lấy UserID của giáo viên đang đăng nhập
            string giaoVienID = CurrentUserID();
            string controllerName = "GiaoVien";

            if (string.IsNullOrEmpty(giaoVienID))
            {
                TempData["Loi"] = "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Account");
            }

            try
            {
                // 1. KIỂM TRA QUYỀN SỞ HỮU TRƯỚC KHI SỬA
                var cauHoi = db.CAUHOIs.SingleOrDefault(x => x.CauHoiID == CauHoiID);

                if (cauHoi == null)
                {
                    TempData["Loi"] = "Không tìm thấy câu hỏi để sửa.";
                    return RedirectToAction("DSCauHoiTheoMon", controllerName);
                }

                if (cauHoi.NguoiTao != giaoVienID)
                {
                    TempData["Loi"] = "Bạn không có quyền sửa câu hỏi này vì bạn không phải người tạo.";
                    return RedirectToAction("DSCauHoiTheoMon", controllerName);
                }

                // 2. VÒNG LẶP CẬP NHẬT ĐÁP ÁN
                for (int i = 0; i < DapAnID.Length; i++)
                {
                    string idDapAn = DapAnID[i]; // Lấy ID đáp án (String)

                    var dapAnRow = db.DAPANs.SingleOrDefault(d => d.DapAnID == idDapAn);

                    if (dapAnRow != null)
                    {
                        // Cập nhật nội dung đáp án mới
                        dapAnRow.NoiDungDapAn = DapAnText[i];

                        // Cập nhật trạng thái Đúng/Sai 
                        dapAnRow.Dung = (i + 1 == DapAnDungIndex); // So sánh index vòng lặp (0, 1, 2, 3) với giá trị radio button (1, 2, 3, 4)
                    }
                }
                db.SubmitChanges();

                TempData["ThongBao"] = "Cập nhật đáp án thành công!";

                // Quay về trang Xem Chi Tiết 
                return RedirectToAction("XemChiTiet", controllerName, new { id = CauHoiID });
            }
            catch (Exception ex)
            {
                // Xử lý lỗi
                TempData["Loi"] = "Lỗi cập nhật: " + ex.Message;

                // Quay về trang Sửa để người dùng nhập lại (hoặc về trang danh sách)
                return RedirectToAction("SuaDapAn", controllerName, new { id = CauHoiID });
            }
        }

        [HttpPost]
        [ValidateInput(false)]
        public ActionResult TaoCauHoi(string MonHocID, string NoiDung, string DoKho, string DA1, string DA2, string DA3, string DA4, int DapAnDungIndex)
        {
            // Lấy UserID của giáo viên đang đăng nhập
            string maNguoiTao = CurrentUserID();
            string controllerName = "GiaoVien";

            // Kiểm tra bảo mật
            if (string.IsNullOrEmpty(maNguoiTao))
            {
                TempData["Loi"] = "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Account");
            }

            try
            {
                // TẠO CÂU HỎI
                var cauHoi = new CAUHOI();
                cauHoi.MonHocID = MonHocID;
                cauHoi.NoiDung = NoiDung;
                cauHoi.DoKho = DoKho;

                // GÁN NGƯỜI TẠO BẰNG USERID ĐỘNG CỦA GIÁO VIÊN
                cauHoi.NguoiTao = maNguoiTao;

                cauHoi.NgayTao = DateTime.Now;

                db.CAUHOIs.InsertOnSubmit(cauHoi);
                db.SubmitChanges();

                // Sau khi SubmitChanges lần đầu, LINQ to SQL sẽ tự động cập nhật trường Identity (ID)
                // và trường PERSISTED (CauHoiID) nếu bạn cấu hình đúng. 
                // Lệnh Refresh sau SubmitChanges là cách thủ công để buộc cập nhật.
                db.Refresh(System.Data.Linq.RefreshMode.OverwriteCurrentValues, cauHoi);
                string maCauHoiMoi = cauHoi.CauHoiID;

                // TẠO ĐÁP ÁN
                var listDapAn = new List<DAPAN>();
                // DapAnDungIndex là giá trị radio (1, 2, 3, 4). i là index (0, 1, 2, 3)
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA1, Dung = (DapAnDungIndex == 1) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA2, Dung = (DapAnDungIndex == 2) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA3, Dung = (DapAnDungIndex == 3) });
                listDapAn.Add(new DAPAN { CauHoiID = maCauHoiMoi, NoiDungDapAn = DA4, Dung = (DapAnDungIndex == 4) });

                db.DAPANs.InsertAllOnSubmit(listDapAn);
                db.SubmitChanges();

                var monHoc = db.MONHOCs.SingleOrDefault(m => m.MonHocID == MonHocID);
                string tenMon = (monHoc != null) ? monHoc.TenMonHoc : "";

                TempData["ThongBao"] = "Thêm câu hỏi mới thành công!";

                // ĐIỀU HƯỚNG VỀ CONTROLLER CỦA GIÁO VIÊN
                return RedirectToAction("DSCauHoiTheoMon", controllerName, new { tenMon = tenMon });
            }
            catch (Exception ex)
            {
                TempData["Loi"] = "Lỗi khi thêm: " + ex.Message;

                // Cố gắng lấy lại tên môn để điều hướng
                var monHoc = db.MONHOCs.SingleOrDefault(m => m.MonHocID == MonHocID);
                string tenMon = (monHoc != null) ? monHoc.TenMonHoc : "";

                // ĐIỀU HƯỚNG VỀ CONTROLLER CỦA GIÁO VIÊN
                return RedirectToAction("DSCauHoiTheoMon", controllerName, new { tenMon = tenMon });
            }
        }


        //QUẢN LÝ ĐỀ THI


        // =========================
        // QUẢN LÝ LỊCH THI
        // =========================
        public ActionResult QuanLyLichThi()
        {
            string gvID = CurrentUserID();
            if (string.IsNullOrEmpty(gvID))
                return RedirectToAction("Login", "Account");

            // Lấy danh sách lịch thi của các đề thi do GV này tạo
            var list = (from lt in db.LICHTHIs
                        join dt in db.DETHIs on lt.DeThiID equals dt.DeThiID
                        join l in db.LOPs on lt.LopID equals l.LopID
                        where dt.NguoiTao == gvID    // <-- chỉ lấy đề thi do GV này tạo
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
                        })
                        .OrderByDescending(x => x.NgayThi)
                        .ToList();

            // Danh sách đề thi chỉ của GV này
            ViewBag.DSDeThi = new SelectList(db.DETHIs.Where(d => d.NguoiTao == gvID), "DeThiID", "TenDe");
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

        //xoa de,them lich thi cho de, sua de thi, xem chi tiet de thi,cho cau hoi vao de thi

        public ActionResult QuanLyDeThi()
        {
            string giaoVienID = CurrentUserID();

            if (string.IsNullOrEmpty(giaoVienID))
            {
                TempData["Loi"] = "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Account");
            }

            var data = (from dt in db.DETHIs
                        join m in db.MONHOCs on dt.MonHocID equals m.MonHocID
                        join u in db.NGUOIDUNGs on dt.NguoiTao equals u.UserID
                        where dt.NguoiTao == giaoVienID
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
        [HttpGet]
        public ActionResult TaoDeThi()
        {
            string gvID = CurrentUserID();
            if (string.IsNullOrEmpty(gvID))
                return RedirectToAction("Login", "Account");

            ViewBag.DanhSachMon = db.MONHOCs.ToList();
            return View();
        }


        [HttpPost]
        public ActionResult TaoDeThi(string MonHocID, string TenDe, int ThoiGian, int SoLuongCau)
        {
            string gvID = CurrentUserID();
            if (string.IsNullOrEmpty(gvID))
                return RedirectToAction("Login", "Account");

            // 🔹 Đếm số câu hỏi theo môn
            int tongCauHoi = db.CAUHOIs.Count(ch => ch.MonHocID == MonHocID);

            if (tongCauHoi < SoLuongCau)
            {
                TempData["Loi"] = $"Môn học chỉ có {tongCauHoi} câu hỏi. Không đủ để tạo đề {SoLuongCau} câu.";
                return RedirectToAction("TaoDeThi");
            }

            // 🔹 TẠO ĐỀ THI
            var deThi = new DETHI
            {
                TenDe = TenDe,
                MonHocID = MonHocID,
                ThoiGian = ThoiGian,
                TongSoCau = SoLuongCau,
                NgayTao = DateTime.Now,
                NguoiTao = gvID
            };

            db.DETHIs.InsertOnSubmit(deThi);
            db.SubmitChanges(); // 🔥 BẮT BUỘC để có DeThiID

            // 🔹 LẤY CÂU HỎI NGẪU NHIÊN
            var cauHoiDuocChon = db.CAUHOIs
                .Where(ch => ch.MonHocID == MonHocID)
                .OrderBy(x => Guid.NewGuid())
                .Take(SoLuongCau)
                .ToList();

            foreach (var ch in cauHoiDuocChon)
            {
                CHITIET_DETHI ct = new CHITIET_DETHI
                {
                    DeThiID = deThi.DeThiID,
                    CauHoiID = ch.CauHoiID
                  
                };

                db.CHITIET_DETHIs.InsertOnSubmit(ct);
            }

            db.SubmitChanges();

            TempData["ThongBao"] = "Tạo đề thi thành công!";
            return RedirectToAction("QuanLyDeThi");
        }



        public ActionResult ChiTietDeThi(string id)
        {
            var deThi = db.DETHIs.FirstOrDefault(x => x.DeThiID == id);
            if (deThi == null)
                return RedirectToAction("QuanLyDeThi");

            var cauHoi = db.CAUHOIs
                           .Where(ch => ch.MonHocID == deThi.MonHocID)
                           .OrderBy(x => Guid.NewGuid())
                           .Take(deThi.TongSoCau ?? 0)
                           .ToList();

            var dapAn = db.DAPANs.ToList();

            ViewBag.TenDe = deThi.TenDe;
            ViewBag.ThoiGian = deThi.ThoiGian;
            ViewBag.DapAn = dapAn;

            return View(cauHoi);
        }

        public ActionResult XoaDeThi(string id)
        {
            var de = db.DETHIs.FirstOrDefault(x => x.DeThiID == id);

            if (de != null)
            {
                db.DETHIs.DeleteOnSubmit(de);
                db.SubmitChanges();
            }

            TempData["ThongBao"] = "Xóa đề thi thành công!";
            return RedirectToAction("QuanLyDeThi");
        }
        // =========================
        // QUẢN LÝ KẾT QUẢ SINH VIÊN
        // =========================
        public ActionResult QuanLyKetQuaSinhVien()
        {
            string gvID = CurrentUserID();
            if (string.IsNullOrEmpty(gvID))
                return RedirectToAction("Login", "Account");

            var data = (from bl in db.BAILAMs
                        join dt in db.DETHIs on bl.DeThiID equals dt.DeThiID
                        join nd in db.NGUOIDUNGs on bl.UserID equals nd.UserID
                    
                        where dt.NguoiTao == gvID
                        orderby bl.ThoiGianNop descending
                        select new KetQuaSinhVienDTO
                        {
                            BaiLamID = bl.ID,
                            UserID = nd.UserID,
                            HoTen = nd.HoTen,

                            DeThiID = dt.DeThiID,
                            TenDe = dt.TenDe,

                           
                           

                            Diem = bl.Diem,
                            ThoiGianNop = bl.ThoiGianNop
                        }).ToList();


            return View(data);
        }



    }
}
