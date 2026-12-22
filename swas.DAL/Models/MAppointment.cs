using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace swas.DAL.Models
{
    public class MAppointment
    {
        [Key]
        [Column("ApptId", TypeName = "int")]
        public int ApptId { get; set; }

        public string AppointmentName { get; set; }=string.Empty;
        public bool IsActive { get; set; }
        public int Updatedby { get; set; }
        public DateTime UpdatedOn { get; set; }
    }
}
