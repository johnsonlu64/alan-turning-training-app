using System.Collections.ObjectModel;
using TuringTrainer.Models;
using TuringTrainer.Services.Repositories;

namespace TuringTrainer.BusinessLogic;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;

    public NotificationService(INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public ObservableCollection<Notification> Notifications => _notificationRepository.Notifications;

    public async Task SelectNotificationsForCoach(Guid coachId, Guid? organizationId)
    {
        if (coachId == Guid.Empty)
            return;

        await _notificationRepository.SelectNotificationsForCoach(coachId, organizationId);
    }
}
