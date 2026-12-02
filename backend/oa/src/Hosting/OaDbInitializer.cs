using mooSQL.data;
using mooSQL.data.model;
using SleveenAdmin.Foundation.Data;
using SleveenAdmin.Foundation.DI;
using SleveenAdmin.Oa.ExternalMail.DBLayer;
using SleveenAdmin.Oa.Mail.DBLayer;
using SleveenAdmin.Oa.Meeting.DBLayer;
using SleveenAdmin.Oa.Plan.DBLayer;
using SleveenAdmin.Oa.TaskDomain.DBLayer;

namespace SleveenAdmin.Oa.Hosting;

[Scoped]
public sealed class OaDbInitializer
{
    private static readonly Type[] EntityTypes =
    [
        typeof(OaMailEntity),
        typeof(OaMailAttachEntity),
        typeof(OaMailDeptAgentEntity),
        typeof(OaExtAccountEntity),
        typeof(OaExtMailEntity),
        typeof(OaExtAttachEntity),
        typeof(OaExtRecentEntity),
        typeof(OaTaskEntity),
        typeof(OaTaskAssigneeEntity),
        typeof(OaTaskReportEntity),
        typeof(OaTaskReplyEntity),
        typeof(OaTaskAttachEntity),
        typeof(OaMeetingRoomEntity),
        typeof(OaMeetingEntity),
        typeof(OaMeetingAttendeeEntity),
        typeof(OaMeetingReceiptEntity),
        typeof(OaMeetingAttendRecordEntity),
        typeof(OaMeetingAttachEntity),
        typeof(OaPlanEntity),
        typeof(OaPlanAttachEntity)
    ];

    private readonly DBInsCash _cash;

    public OaDbInitializer(DBInsCash cash) => _cash = cash;

    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var db = _cash.getInstance(MooSqlSetup.DefaultPosition);
        db.useDDL().doInitTable(new DMLOption(), EntityTypes);
        return Task.CompletedTask;
    }
}
