using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.DomainLayers.Enums
{
    /// <summary>Trạng thái của thực thể.</summary>
    public enum EntityStatus
    {
        /// <summary>Chưa xác định.</summary>
        None,
        /// <summary>Đang hoạt động.</summary>
        Active,
        /// <summary>Tạm dừng.</summary>
        Paused,
        /// <summary>Đã xóa.</summary>
        Deleted,
        /// <summary>Bị khóa.</summary>
        Blocked, 
        Pending
    }
}