namespace TDevElectronics.Models.Enums
{
    /// <summary>Trạng thái yêu cầu hủy đơn: chờ duyệt, đã duyệt, bị từ chối; Direct = admin hủy thẳng (không qua yêu cầu của khách).</summary>
    public enum CancelRequestStatus { Pending, Approved, Rejected, Direct }
}
