namespace galaxy_api.Dtos.Common;

// สาเหตุที่ service ทำไม่สำเร็จ: error + ค่าประกอบ (ถ้ามี)
public sealed record ServiceFailure(ErrorStatus Error, IReadOnlyList<string>? Values = null)
{
    // เมื่อ error อ้างถึง field ที่มี id ไม่พบ (400): field เช่น roleIds และชื่อเรื่องของ id นั้น เช่น ROLE
    public string? Field { get; init; }
    public string? FieldResource { get; init; }

    // ข้อความของ field ที่ไม่ผ่านกติกา (ชื่อข้อความในไฟล์คำแปล) ใช้แทน "ไม่พบ" ของ FieldResource
    public string? FieldMessage { get; init; }

    // field นี้ไม่ผ่านกติกาของ service -> 400 พร้อม errors ของ field นั้น
    public static ServiceFailure InvalidField(string field, string messageKey) =>
        new(ErrorStatus.ValidationFailed) { Field = field, FieldMessage = messageKey };

    // id ใน field อ้างถึงข้อมูลที่ไม่มีอยู่ -> 400 พร้อม errors ของ field นั้น
    public static ServiceFailure MissingReferences(string field, string resource, IEnumerable<Guid> ids) =>
        new(ErrorStatus.ValidationFailed, ids.Select(x => x.ToString()).ToList())
        {
            Field = field,
            FieldResource = resource
        };
}

// ผลลัพธ์ของ service: ข้อมูล หรือสาเหตุที่ไม่สำเร็จ
// service ไม่ต้องเรียก Ok/Fail: return ข้อมูล หรือ return ErrorStatus.X ได้เลย
// controller ส่งต่อให้ Respond() ใน ApiController ซึ่งเป็นคนเลือกตอบ Success หรือ error
public sealed record ServiceResult<T>
{
    public T? Data { get; private init; }
    public ServiceFailure? Failure { get; private init; }

    public bool IsSuccess => Failure is null;

    public static implicit operator ServiceResult<T>(T data) => new() { Data = data };
    public static implicit operator ServiceResult<T>(ErrorStatus error) => new() { Failure = new ServiceFailure(error) };
    public static implicit operator ServiceResult<T>(ServiceFailure failure) => new() { Failure = failure };
}
