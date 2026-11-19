using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class GarantedLevel
{
    public int index; // отсчет от 1
    public GameObject level;
}
public class RoundModel
{
    public int countLevel;
    private int currentLevel;
    public List<GarantedLevel> garantedLevels;
}
