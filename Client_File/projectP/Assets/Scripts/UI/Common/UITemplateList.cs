using System;
using System.Collections.Generic;
using UnityEngine;

// 프리팹에 하나 놓아 둔 견본(template)을 필요한 만큼 복제해 목록을 그린다. 남는 것은 지우지 않고 꺼 두었다가 다시 쓴다.
public sealed class UITemplateList<T> where T : Component
{
    private readonly T mTemplate;
    private readonly List<T> mItems = new List<T>();

    public UITemplateList(T template)
    {
        mTemplate = template;
        template.gameObject.SetActive(false);
    }

    // Show로 그린 index번째 항목.
    public T this[int index] => mItems[index];

    public void Show(int count, Action<T, int> bind)
    {
        while (mItems.Count < count)
            mItems.Add(UnityEngine.Object.Instantiate(mTemplate, mTemplate.transform.parent));

        for (int i = 0; i < mItems.Count; i++)
        {
            bool isUsed = i < count;
            if (mItems[i].gameObject.activeSelf != isUsed)
                mItems[i].gameObject.SetActive(isUsed);
            if (isUsed)
                bind(mItems[i], i);
        }
    }

    public void Show<TData>(IReadOnlyList<TData> datas, Action<T, TData> bind) => Show(datas.Count, (item, i) => bind(item, datas[i]));
}
