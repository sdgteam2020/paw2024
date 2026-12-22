namespace swas.BAL.DTO
{
    public class DTOAppointmentResponse
    {
        public int ApptId { get; set; }
        public string AppointmentName { get; set; }=string.Empty;
        public bool IsActive { get; set; }

    }
}
