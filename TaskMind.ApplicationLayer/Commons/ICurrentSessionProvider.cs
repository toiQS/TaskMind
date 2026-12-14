namespace TaskMind.ApplicationLayer.Commons
{
    /// <summary>Cung cấp danh tính người dùng gắn với yêu cầu hiện tại.</summary>
    public interface ICurrentSessionProvider
    {
        /// <summary>Lấy ID người dùng hiện tại, hoặc <see langword="null"/> nếu chưa xác thực.</summary>
        Guid? GetUserId();
    }
}
