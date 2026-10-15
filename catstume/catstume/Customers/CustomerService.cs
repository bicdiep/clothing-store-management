using System.Collections.Generic;
using Npgsql;

namespace catstume.Customers
{
    public enum DeleteResult { Deleted, Deactivated }

    /// <summary>
    /// Nghiệp vụ khách hàng: kiểm tra dữ liệu, xử lý trùng SĐT, xóa mềm.
    /// Giao diện chỉ gọi lớp này, không gọi Repository trực tiếp.
    /// </summary>
    public class CustomerService
    {
        private readonly CustomerRepository _repo = new CustomerRepository();

        public List<Customer> GetAll() => _repo.GetAll();

        public Customer GetById(int id) => _repo.GetById(id);

        /// <summary>Tìm theo tên / SĐT / mã. isActive = null: lấy cả đang hoạt động và ngưng.</summary>
        public List<Customer> Search(string keyword, bool? isActive) => _repo.Search(keyword, isActive);

        public bool HasOrders(int customerId) => _repo.HasOrders(customerId);

        /// <summary>
        /// Thêm (CustomerId = 0) hoặc sửa. Trả về danh sách lỗi; rỗng = thành công.
        /// </summary>
        public List<string> Save(Customer c)
        {
            CustomerValidator.Normalize(c);
            var errors = CustomerValidator.Validate(c);
            if (errors.Count > 0) return errors;

            try
            {
                if (c.CustomerId == 0)
                    c.CustomerId = _repo.Insert(c);
                else
                    _repo.Update(c);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                // Ràng buộc UNIQUE của phone trong DB
                errors.Add("Số điện thoại này đã thuộc về một khách hàng khác.");
            }
            return errors;
        }

        /// <summary>
        /// Khách chưa có đơn: xóa hẳn. Khách đã có đơn: chuyển sang ngưng.
        /// </summary>
        public DeleteResult Delete(int customerId)
        {
            if (_repo.HasOrders(customerId))
            {
                _repo.Deactivate(customerId);
                return DeleteResult.Deactivated;
            }
            _repo.Delete(customerId);
            return DeleteResult.Deleted;
        }
    }
}