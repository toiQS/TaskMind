using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.Apps.Models.locals
{
    public sealed class SavedSessionModel
    {
        public string Email { get; set; } = string.Empty;
        // Base64 của dữ liệu đã mã hóa DPAPI (token hoặc mật khẩu)
        public string Secret { get; set; } = string.Empty;
    }
}
