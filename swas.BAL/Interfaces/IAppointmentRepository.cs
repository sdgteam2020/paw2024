using swas.BAL.DTO;
using swas.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace swas.BAL.Interfaces
{
    public interface IAppointmentRepository : IGenericRepositoryDL<MAppointment>
    {
        public Task<DTOAppointmentResponse?> GetByApptId(short ApptId);
        public Task<List<DTOAppointmentResponse>> GetALLByAppointmentName(string AppointmentName);
    }
}
