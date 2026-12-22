using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using swas.BAL.Helpers;
using swas.BAL.Interfaces;
using swas.BAL.Repository;
using swas.BAL.Utility;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace swas.BAL
{
    public static class ServiceRegistration
    {
        public static void AddInfrastructure(this IServiceCollection services)
        {
            services.AddSingleton<IAuthorizationHandler, CustomAuthorizationHandler>();
            services.AddScoped<IActionsRepository, ActionsRepository>();
            services.AddScoped<IAttHistoryRepository, AttHistoryRepository>();
            services.AddScoped<IChartService, ChartService>();
            services.AddScoped<ICommentRepository, CommentRepository>();
            services.AddScoped<IDdlRepository, DdlRepository>();
            services.AddScoped<ISoftwareTypeRepository, SoftwareTypeRepository>();
            services.AddScoped<IProjectsRepository, ProjectsRepository>();
            services.AddScoped<IProjStakeHolderMovRepository, ProjStakeHolderMovRepository>();
            services.AddScoped<IProjStakeHolderCcMovRepository, ProjStakeHolderCcMovRepository>();
            services.AddScoped<IStagesRepository, StagesRepository>();
            services.AddScoped<IStakeHolderRepository, StakeHolderRepository>();
            services.AddScoped<IStatusRepository, StatusRepository>();
            services.AddScoped<IUnitRepository, UnitRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IRankRepository, RankRepository>();
            services.AddScoped<IProjComments, ProjComments>();
            services.AddScoped<IStkStatusRepository, StkStatusRepository>();
            services.AddScoped<IStkCommentRepository, StkCommentRepository>();
            services.AddScoped<IUnitStatusMapping, UnitStatusMapping>();
            services.AddScoped<IStatusActionsMapping, StatusActionsMapping>();
            services.AddScoped<IChatRepository, ChatRepository>();
            services.AddScoped<IUserMapChatRepository, UserMapChatRepository>();
            services.AddScoped<ITrnChatMsgRepository, TrnChatMsgRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<IActionExceptionRepository, ActionExceptionRepository>();
            services.AddScoped<IDateApprovalRepository, DateApprovalRepository>();
            services.AddScoped<IRemainder, RemainderRepository>();
            services.AddScoped<ILegacyHistoryRepository, LegacyHistoryRepository>();
            services.AddScoped<IWatermarkRepository, WatermarkRepository>();
            services.AddScoped<ICertificateService, CertificateService>();

            services.AddScoped<IPermissionMasterRepository, PermissionMasterRepository>();
            services.AddScoped<IRolePermissionRepository, RolePermissionRepository>();
            services.AddScoped<IUserPermissionRepository, UserPermissionRepository>();
            services.AddScoped<IUnitPermissionRepository, UnitPermissionRepository>();
            services.AddScoped<IPermissionControlRepository, PermissionControlRepository>();
            services.AddScoped<IAuditlogRepository, AuditlogRepository>();
            services.AddScoped<IAppointmentRepository, AppointmentRepository>();
        }
    }
}
