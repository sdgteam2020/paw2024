namespace swas.BAL.DTO
{
    public class DTOAppointmentResponse
    {
        public short ApptId { get; set; }
        public string AppointmentName { get; set; }=string.Empty;
        public bool IsActive { get; set; }

    }
}
