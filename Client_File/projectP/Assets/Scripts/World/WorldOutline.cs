using UnityEngine;

// 그림 하나의 둘레에 한 칸 두께의 흰 테두리를 두른다. 같은 그림을 네 방향으로 한 칸씩 밀어 대상 바로 뒤에 그린다.
// 미는 일은 셰이더(World/SpriteOutline)가 한다. 오브젝트를 옮기면 높이로 정하는 앞뒤 순서까지 바뀐다.
public class WorldOutline : MonoBehaviour
{
    private static readonly int OFFSET = Shader.PropertyToID("_Offset");
    private static readonly Vector2[] DIRECTIONS = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
    // 대상보다 아주 조금 위에 있어야 바로 뒤에 그려진다.
    private static readonly Vector3 BEHIND = new Vector3(0f, 0.002f, 0f);

    private readonly SpriteRenderer[] mCopies = new SpriteRenderer[DIRECTIONS.Length];
    private readonly Material[] mMaterials = new Material[DIRECTIONS.Length];

    public static WorldOutline Create(Material material)
    {
        var outline = new GameObject(nameof(WorldOutline)).AddComponent<WorldOutline>();
        for (int i = 0; i < DIRECTIONS.Length; i++)
        {
            outline.mMaterials[i] = new Material(material);
            outline.mMaterials[i].SetVector(OFFSET, DIRECTIONS[i] * WorldMotion.DOT);
            outline.mCopies[i] = new GameObject("Copy" + i).AddComponent<SpriteRenderer>();
            outline.mCopies[i].sharedMaterial = outline.mMaterials[i];
            outline.mCopies[i].transform.SetParent(outline.transform, false);
        }
        return outline;
    }

    private void OnDestroy()
    {
        foreach (var material in mMaterials)
            Destroy(material);
    }

    // 대상의 지금 모습 그대로 맞춘다. 움직이거나 그림이 바뀌므로 보이는 동안 매 프레임 부른다. null이면 숨긴다.
    public void Show(SpriteRenderer target)
    {
        gameObject.SetActive(target != null);
        if (target == null)
            return;

        transform.SetPositionAndRotation(target.transform.position + BEHIND, target.transform.rotation);
        transform.localScale = target.transform.lossyScale;
        foreach (var copy in mCopies)
        {
            copy.sprite = target.sprite;
            copy.flipX = target.flipX;
            copy.flipY = target.flipY;
            copy.drawMode = target.drawMode;
            if (target.drawMode != SpriteDrawMode.Simple)
                copy.size = target.size;
            copy.spriteSortPoint = target.spriteSortPoint;
            copy.sortingLayerID = target.sortingLayerID;
            copy.sortingOrder = target.sortingOrder;
        }
    }
}
