using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using catstume.Core.DTOs.Customers;
using catstume.Services;

namespace catstume.Customers
{
    public enum DeleteResult { Deleted, Deactivated }

    /// <summary>
    /// Nghiệp vụ khách hàng phía client (U12): gọi Web API /api/customers, không truy cập DB trực tiếp.
    /// Kiểm tra dữ liệu ở client chỉ để báo lỗi sớm; server vẫn kiểm tra lại.
    /// Giao diện chỉ gọi lớp này.
    /// </summary>
    public class CustomerService
    {
        private readonly IApiClient _api;

        public CustomerService(IApiClient? api = null)
        {
            _api = api ?? ApiClient.Instance;
        }

        private static Customer ToModel(CustomerDto d) => new Customer
        {
            CustomerId = d.CustomerId,
            FullName = d.FullName,
            Phone = d.Phone,
            Email = d.Email,
            Address = d.Address,
            CreatedAt = d.CreatedAt,
            IsActive = d.IsActive
        };

        public async Task<List<Customer>> GetAllAsync() => await SearchAsync("", null);

        public async Task<Customer?> GetByIdAsync(int id)
        {
            try
            {
                var dto = await _api.GetAsync<CustomerDto>($"customers/{id}");
                return dto == null ? null : ToModel(dto);
            }
            catch (ApiException ex) when (ex.StatusCode == 404)
            {
                return null;
            }
        }

        /// <summary>Tìm theo tên / SĐT / mã. isActive = null: lấy cả đang hoạt động và ngưng. limit: số dòng tối đa.</summary>
        public async Task<List<Customer>> SearchAsync(string keyword, bool? isActive, int? limit = null)
        {
            var query = new List<string>();
            if (!string.IsNullOrWhiteSpace(keyword)) query.Add("keyword=" + Uri.EscapeDataString(keyword.Trim()));
            if (isActive.HasValue) query.Add("isActive=" + (isActive.Value ? "true" : "false"));
            if (limit.HasValue) query.Add("limit=" + limit.Value);

            string url = query.Count == 0 ? "customers" : "customers?" + string.Join("&", query);
            var list = await _api.GetAsync<List<CustomerDto>>(url);
            return (list ?? new List<CustomerDto>()).Select(ToModel).ToList();
        }

        /// <summary>
        /// Thêm (CustomerId = 0) hoặc sửa. Trả về danh sách lỗi; rỗng = thành công.
        /// Lỗi 400/409 từ server được đổi thành thông báo; lỗi khác (401/403/mạng/500) ném ApiException để UI xử lý.
        /// </summary>
        public async Task<List<string>> SaveAsync(Customer c)
        {
            CustomerValidator.Normalize(c);
            var errors = CustomerValidator.Validate(c);
            if (errors.Count > 0) return errors;

            try
            {
                if (c.CustomerId == 0)
                {
                    var req = new CreateCustomerRequest
                    {
                        FullName = c.FullName, Phone = c.Phone, Email = c.Email,
                        Address = c.Address, IsActive = c.IsActive
                    };
                    var created = await _api.PostAsync<CreateCustomerRequest, CustomerDto>("customers", req);
                    if (created != null) c.CustomerId = created.CustomerId;
                }
                else
                {
                    var req = new UpdateCustomerRequest
                    {
                        FullName = c.FullName, Phone = c.Phone, Email = c.Email,
                        Address = c.Address, IsActive = c.IsActive
                    };
                    await _api.PutAsync<UpdateCustomerRequest, CustomerDto>($"customers/{c.CustomerId}", req);
                }
            }
            catch (ApiException ex) when (ex.StatusCode == 400 || ex.StatusCode == 409 || ex.StatusCode == 404)
            {
                errors.Add(ex.Detail);
            }
            return errors;
        }

        /// <summary>Khách chưa có đơn: xóa hẳn. Khách đã có đơn: server chuyển sang ngưng (soft delete).</summary>
        public async Task<DeleteResult> DeleteAsync(int customerId)
        {
            var res = await _api.DeleteAsync<CustomerDeleteResultDto>($"customers/{customerId}");
            return res != null && res.Deleted ? DeleteResult.Deleted : DeleteResult.Deactivated;
        }
    }
}
