using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace DiskSortMachine.APP.Tools;

[Serializable]
public class ObservableDictionary<TKey, TValue> : IDictionary<TKey, TValue>, ICollection<TValue>,
	INotifyCollectionChanged,
	INotifyPropertyChanged where TKey : notnull
{
	public ObservableDictionary(Func<TValue, TKey> keySelector, IDictionary<TKey, TValue>? dictionary = null)
	{
		KeySelector = keySelector;
		Dictionary ??= new Dictionary<TKey, TValue>();
	}

	public Func<TValue, TKey> KeySelector { get; init; }
	public IDictionary<TKey, TValue> Dictionary { get; }

	IEnumerator<TValue> IEnumerable<TValue>.GetEnumerator()
	{
		return Dictionary.Values.GetEnumerator();
	}

	public void Add(TValue item)
	{
		var key = KeySelector.Invoke(item);
		Add(key, item);
	}

	public bool Contains(TValue item)
	{
		return Dictionary.Values.Contains(item);
	}

	public void CopyTo(TValue[] array, int arrayIndex)
	{
		Dictionary.Values.CopyTo(array, arrayIndex);
	}

	public bool Remove(TValue item)
	{
		var isRemoved = Dictionary.Values.Remove(item);
		if (isRemoved)
		{
			CollectionChanged?.Invoke(this,
				new NotifyCollectionChangedEventArgs(
					NotifyCollectionChangedAction.Remove,
					null, item));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
		}

		return isRemoved;
	}

	public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
	{
		return Dictionary.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return Dictionary.GetEnumerator();
	}

	public void Add(KeyValuePair<TKey, TValue> item)
	{
		Add(item.Key, item.Value);
	}

	public void Clear()
	{
		var count = Dictionary.Count;
		CollectionChanged?.Invoke(this,
			new NotifyCollectionChangedEventArgs(
				NotifyCollectionChangedAction.Reset, null));
		Dictionary.Clear();
		if (count != Dictionary.Count)
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
	}

	public bool Contains(KeyValuePair<TKey, TValue> item)
	{
		return Dictionary.Contains(item);
	}

	public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
	{
		Dictionary.CopyTo(array, arrayIndex);
	}

	public bool Remove(KeyValuePair<TKey, TValue> item)
	{
		return Remove(item.Key);
	}

	public int Count => Dictionary.Count;
	public bool IsReadOnly => Dictionary.IsReadOnly;

	public void Add(TKey key, TValue value)
	{
		Dictionary.Add(key, value);
		CollectionChanged?.Invoke(this,
			new NotifyCollectionChangedEventArgs(
				NotifyCollectionChangedAction.Add,
				value));
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
	}

	public bool ContainsKey(TKey key)
	{
		return Dictionary.ContainsKey(key);
	}

	public bool Remove(TKey key)
	{
		var isRemoved = Dictionary.Remove(key, out var value);
		if (isRemoved)
		{
			CollectionChanged?.Invoke(this,
				new NotifyCollectionChangedEventArgs(
					NotifyCollectionChangedAction.Remove,
					null, value));
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
		}

		return isRemoved;
	}

	public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
	{
		return Dictionary.TryGetValue(key, out value);
	}

	public TValue this[TKey key]
	{
		get => Dictionary[key];
		set
		{
			var count = Dictionary.Count;
			var hasOldValue = Dictionary.TryGetValue(key, out var oldValue);
			Dictionary[key] = value;
			if (hasOldValue)
				CollectionChanged?.Invoke(this,
					new NotifyCollectionChangedEventArgs(
						NotifyCollectionChangedAction.Replace,
						value, oldValue));
			else
				CollectionChanged?.Invoke(this,
					new NotifyCollectionChangedEventArgs(
						NotifyCollectionChangedAction.Add,
						value));
			if (count != Dictionary.Count)
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
		}
	}

	public ICollection<TKey> Keys => Dictionary.Keys;
	public ICollection<TValue> Values => Dictionary.Values;

	public event NotifyCollectionChangedEventHandler? CollectionChanged;
	public event PropertyChangedEventHandler? PropertyChanged;
}