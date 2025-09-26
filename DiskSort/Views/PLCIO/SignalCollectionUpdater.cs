using System.Collections.ObjectModel;

namespace DiskSortMachine.APP.Views;

public class SignalCollectionUpdater<T>
{
    private readonly ObservableCollection<T> _target;

    private readonly Func<T, T, bool> _isSame;

    private readonly Action<T, T> _updateAction;

    public SignalCollectionUpdater(
        ObservableCollection<T> target,
        Func<T, T, bool> isSame,
        Action<T, T> updateAction)
    {
        _target = target;
        _isSame = isSame;
        _updateAction = updateAction;
    }

    public void Update(IEnumerable<T> newItems)
    {
        var newList = newItems.ToList();
        int min = Math.Min(newList.Count, _target.Count);
        for (int i = 0; i < min; i++)
        {
            var existing =_target[i];
            var newItem = newList[i];
            if (_isSame(existing, newItem))
            {
                _updateAction(existing, newItem);
            }
        }

        //添加新项
        for (int i = _target.Count; i < newList.Count; i++)
        {
            _target.Add(newList[i]);
        }

        //移除多余项
        while (_target.Count> newList.Count)
        {
            _target.RemoveAt(_target.Count - 1);
        }
    }
}