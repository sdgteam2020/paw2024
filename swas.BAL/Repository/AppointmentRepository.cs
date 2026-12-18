using Microsoft.EntityFrameworkCore;
using swas.BAL.DTO;
using swas.BAL.Interfaces;
using swas.DAL;
using swas.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace swas.BAL.Repository
{
    public class AppointmentRepository:GenericRepositoryDL<MAppointment>, IAppointmentRepository
    {
        private readonly ApplicationDbContext _dbContext;
        public AppointmentRepository(ApplicationDbContext context) : base(context)
        {
            _dbContext = context;
        }
        public async Task<DTOAppointmentResponse?> GetByApptId(short ApptId)
        {
            try
            {
                var GetAppt = await (from app in _dbContext.MAppointments.Where(x => x.ApptId == ApptId)
                                     select new DTOAppointmentResponse
                                     {
                                         ApptId = app.ApptId,  
                                         AppointmentName = app.AppointmentName,  
                                     }).FirstOrDefaultAsync();  

                return GetAppt;
            }
            catch (Exception ex)
            {
                return null;  
            }
        }
        public async Task<List<DTOAppointmentResponse>> GetALLByAppointmentName(string AppointmentName)
        {
            try
            {
                var GetALL = await (from A in _context.MAppointments
                                    where A.AppointmentName.Contains(AppointmentName)
                                    && A.IsActive == true  
                                    select new DTOAppointmentResponse
                                    {
                                        ApptId = A.ApptId,  
                                        AppointmentName = A.AppointmentName,  
                                    }).Take(10) 
                              .ToListAsync();  

                return await Task.FromResult(GetALL);
            }
            catch (Exception ex)
            {
                return new List<DTOAppointmentResponse>();
            }
        }
    }
}
