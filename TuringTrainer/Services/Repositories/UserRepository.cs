using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public class UserRepository : IUserRepository
{

    private readonly Supabase.Client _client = Database.getClient();


    public ObservableCollection<User> Users { get; private set; } = new();

    public ObservableCollection<User> ClassMembers { get; private set; } = new();

    public async Task SelectAllUsers()
    {
        try
        {
            var response = await _client.From<User>().Get();
            Users.Clear();

            foreach (var user in response.Models)
            {
                Users.Add(user);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching users: {ex.Message}");
        }
    }

    public Supabase.Gotrue.Session? GetUserSession()
    {
        return _client.Auth.CurrentSession;
    }

    public Supabase.Gotrue.User? GetUser()
    {
        return _client.Auth.CurrentUser;
    }

    public async Task<UserAdditionError> SignUpUser(string email, string password, string username)
    {
        try
        {
            var session = await _client.Auth.SignUp(email, password);
            Console.WriteLine("Failed after client");

            var user = session?.User;
            if (user == null || user.Id == null)
            {
                return UserAdditionError.InvalidFirstName;
            }

            Guid userId = Guid.Parse(user.Id);
            User createdUser = new User(userId, username);
            return await InsertUser(createdUser);
        }
        catch (Supabase.Gotrue.Exceptions.GotrueException ex)
        {
            if (ex.ErrorCode == "user_already_exists")
            {
                return UserAdditionError.UserAlreadyExists;
            }

            Debug.WriteLine("$Signup error", ex);
            return UserAdditionError.DBAdditionError;
        }

    }

    public async Task<UserSignInError> SignInUser(string email, string password)
    {

        var session = await _client.Auth.SignIn(email, password);

        if (session != null)
        {
            return UserSignInError.NoError;
        }
        else
        {
            return UserSignInError.DBSigninError;
        }
    }

    public async Task<UserSignoutError> SignOutUser()
    {
        try
        {
            await _client.Auth.SignOut();
            return UserSignoutError.NoError;
        }
        catch
        {
            return UserSignoutError.DBSignoutError;
        }
    }




    public async Task SelectAllUsersByGroup(string groupId)
    {
        return;
    }

    public async Task SelectAllUsersByClass(string classId)
    {
        try
        {
            ClassMembers.Clear();

            if (!Guid.TryParse(classId, out Guid classGuid))
            {
                return;
            }

            var groups = await _client.From<TuringTrainer.Models.Group>().Where(g => g.ClassId == classGuid).Get();

            var groupIds = new HashSet<Guid>();
            foreach (var group in groups.Models)
            {
                groupIds.Add(group.GroupId);
            }

            var memberships = await _client.From<UserInGroup>().Get();

            var userIds = new HashSet<Guid>();
            foreach (var membership in memberships.Models)
            {
                if (groupIds.Contains(membership.GroupId))
                {
                    userIds.Add(membership.UserId);
                }
            }

            var userResponse = await _client.From<User>().Get();
            foreach (var user in userResponse.Models)
            {
                if (userIds.Contains(user.UserId))
                {
                    ClassMembers.Add(user);
                }
            }
        }
        catch (Exception ex)
        {
            ClassMembers.Clear();
            Console.WriteLine("Error fetching users by class: " + ex.Message);
        }
    }

    public async Task SelectAllUsersBySport(string sportId)
    {
        return;
    }

    public async Task<User?> SelectUser(Guid userId)
    {
        var response = await _client.From<User>().Where(user => user.UserId == userId).Get();
        if (response != null)
        {
            return response!.Models.FirstOrDefault();
        }
        return null;
    }

    public async Task<UserAdditionError> InsertUser(User user)
    {
        try
        {
            var response = await _client.From<User>().Insert(user);
            if (response.Models.Any())
            {
                Users.Add(response.Models.First());
            }
            else
            {
                return UserAdditionError.DuplicateUserId;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Insert failed, {0}", ex);
            return ex.Message.Contains("already exists") ? UserAdditionError.DuplicateUserId : UserAdditionError.DBAdditionError;
        }
        return UserAdditionError.NoError;
    }

    public async Task<UserEditError> UpdateUser(User userToUpdate, string firstName, string middleInitial, string lastName, bool isCoach)
    {
        try
        {
            var response = await _client.From<User>()
                .Where(user => user.UserId == userToUpdate.UserId)
                .Set(user => user.FirstName, firstName)
                .Set(user => user.MiddleInitial, middleInitial)
                .Set(user => user.LastName, lastName)
                .Update();

            var updatedUser = response.Models.SingleOrDefault();
            if (updatedUser == null)
            {
                return UserEditError.UserNotFound;
            }

            userToUpdate.FirstName = updatedUser.FirstName;
            userToUpdate.MiddleInitial = updatedUser.MiddleInitial;
            userToUpdate.LastName = updatedUser.LastName;

            return UserEditError.NoError;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Update failed: " + ex);
            return UserEditError.DBEditError;
        }
    }

    public async Task<UserDeletionError> DeleteUser(User userToDelete)
    {
        try
        {
            var response = await _client.From<User>().Delete(userToDelete);
            if (response.Models.Any())
            {
                Console.WriteLine($"{Users.Count}");
                Users.Remove(userToDelete);
                Console.WriteLine($"{Users.Count}");
            }
            else
            {
                return UserDeletionError.UserNotFound;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Delete failed, {0}", ex);
            return UserDeletionError.DBDeletionError;
        }
        return UserDeletionError.NoError;
    }

    public async Task<UserAvatarError> UploadAvatar(Guid userId, FileResult photo)
    {
        try
        {
            string fileName = $"{userId}/{Guid.NewGuid()}.png";

            using var stream = await photo.OpenReadAsync();
            using var memoryStream = new MemoryStream();

            await stream.CopyToAsync(memoryStream);
            await _client.Storage.From("avatars").Upload(memoryStream.ToArray(), fileName);

            string avatarUrl = _client.Storage.From("avatars").GetPublicUrl(fileName);

            UserAvatarError result = await UpdateAvatar(userId, avatarUrl);
            if (result != UserAvatarError.NoError)
            {
                return result;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Avatar upload failed, {0}", ex);
            return UserAvatarError.UploadFailed;
        }

        return UserAvatarError.NoError;
    }

    public async Task<UserAvatarError> UpdateAvatar(Guid userId, string? avatarUrl)
    {
        try
        {
            await _client.From<User>().Where(user => user.UserId == userId).Set(user => user.AvatarUrl, avatarUrl).Update();

            User? updatedUser = await SelectUser(userId);
            if (updatedUser == null)
            {
                return UserAvatarError.UserNotFound;
            }

            if (updatedUser.AvatarUrl != avatarUrl)
            {
                return UserAvatarError.DBEditError;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Avatar update failed, {0}", ex);
            return UserAvatarError.DBEditError;
        }

        return UserAvatarError.NoError;
    }
}
