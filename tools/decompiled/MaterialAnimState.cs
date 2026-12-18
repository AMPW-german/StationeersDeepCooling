using System;
using Assets.Scripts;
using UnityEngine;

namespace Effects;

[Serializable]
public class MaterialAnimState
{
	[SerializeField]
	private string name;

	[ReadOnly]
	public int Id;

	[SerializeField]
	private Material[] materials;

	public void ApplyTo(MeshRenderer renderer)
	{
		Material[] sharedMaterials = ((Renderer)renderer).sharedMaterials;
		for (int i = 0; i < materials.Length; i++)
		{
			if (Object.op_Implicit((Object)(object)materials[i]))
			{
				sharedMaterials[i] = materials[i];
			}
		}
		((Renderer)renderer).materials = sharedMaterials;
	}

	public void ApplyTo(Light l)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		((Behaviour)l).enabled = true;
		l.color = materials[0].color;
	}
}
