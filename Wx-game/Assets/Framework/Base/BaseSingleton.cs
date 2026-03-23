using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BaseSingleton<T> : MonoBehaviour where T:BaseSingleton<T>
{
    private static T _Instance;
    public static T Instance { get { return _Instance; } }

    void Awake()
    {
        if (Instance == null)
        {
            _Instance = this as T;
            DontDestroyOnLoad(this.gameObject);
        }
        else
        {
            Destroy(this.gameObject);
        }
    }

    protected virtual void OnDestroy()
    {
        // 当单例对象被主动 Destroy 时，清空静态引用，允许后续重新创建。
        if (_Instance == this)
            _Instance = null;
    }
}
