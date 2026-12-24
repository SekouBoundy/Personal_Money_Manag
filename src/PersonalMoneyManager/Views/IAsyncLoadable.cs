using System.Threading.Tasks;

namespace PersonalMoneyManager.Views;

public interface IAsyncLoadable
{
    Task LoadDataAsync();
}
