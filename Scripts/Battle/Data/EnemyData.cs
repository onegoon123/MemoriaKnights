using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemy", menuName = "Data/Enemy")]
public class EnemyData : ScriptableObject
{
    [Header("Info")]
    public string enemyName;
    public Sprite icon;
    public Sprite characterSprite;
    public GameObject prefab;

    [Header("Base Stats")]
    public float baseMaxHp;
    public float baseAttack;
    public float moveSpeed;
    public float attackRange;
    public float attackSpeed;
}