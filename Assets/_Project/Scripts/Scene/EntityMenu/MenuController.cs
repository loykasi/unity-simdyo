using UnityEngine;

public class MenuController : MonoBehaviour
{
    [SerializeField] private EntityMenu _entityMenu;
    [SerializeField] private SceneMenu _sceneMenu;

    private void Awake()
    {
        _entityMenu.Setup();
    }

    private void OnEnable()
    {
        ObjectManager.Instance.OnObjectSelected += OnObjectSelected;
        ObjectManager.Instance.OnObjectDeselected += OnObjectDeselected;
    }

    private void OnDisable()
    {
        if (ObjectManager.Instance)
        {
            ObjectManager.Instance.OnObjectSelected -= OnObjectSelected;
            ObjectManager.Instance.OnObjectDeselected -= OnObjectDeselected;
        }
    }

    private void Start()
    {
        _entityMenu.Close();
        _sceneMenu.Open();
    }

    private void OnObjectSelected(SceneEntity entity)
    {
        _sceneMenu.Close();
        _entityMenu.Open();
    }

    private void OnObjectDeselected()
    {
        if (ObjectManager.Instance.SelectionGroup.Count > 0)
        {
            _entityMenu.Open();
        }
        else
        {
            _sceneMenu.Open();
            _entityMenu.Close();   
        }        
    }

}