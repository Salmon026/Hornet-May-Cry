// 来源程序集: Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll
// MVID: d16b7df8836a4f5694711c32983a4eee
// 程序集 SHA-256: 70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB
// 工具: DecompilerServer 1.3.7.0 (MCP) via tools/decompiler_mcp_client.py
// 日期: 2026-08-11
// 说明: 本文件为 MCP 反编译摘录，用于 Key 查证，不进入发布包。

// BlueHealth 组件成员:

//   Field Int32 <ActiveCount>k__BackingField <ActiveCount>k__BackingField;  // memberId d16b7df8836a4f5694711c32983a4eee:04003A8B:F
//   Property Int32 ActiveCount ActiveCount;  // memberId d16b7df8836a4f5694711c32983a4eee:17000662:P
//   Method Void CheckPoison() CheckPoison;  // memberId d16b7df8836a4f5694711c32983a4eee:060037BC:M
//   Field PlayMakerFSM controlFsm controlFsm;  // memberId d16b7df8836a4f5694711c32983a4eee:04003A88:F
//   Field Boolean isActive isActive;  // memberId d16b7df8836a4f5694711c32983a4eee:04003A8A:F
//   Method Void MarkActive() MarkActive;  // memberId d16b7df8836a4f5694711c32983a4eee:060037BA:M
//   Method Void MarkInactive() MarkInactive;  // memberId d16b7df8836a4f5694711c32983a4eee:060037BB:M
//   Method Void OnDisable() OnDisable;  // memberId d16b7df8836a4f5694711c32983a4eee:060037B9:M
//   Method Void RemovePoison() RemovePoison;  // memberId d16b7df8836a4f5694711c32983a4eee:060037BD:M
//   Method Void Reset() Reset;  // memberId d16b7df8836a4f5694711c32983a4eee:060037B8:M
//   Field HeroController setOnHc setOnHc;  // memberId d16b7df8836a4f5694711c32983a4eee:04003A89:F

// PlayerData.healthBlue 使用点（find_usages 摘要）:
//   HeroAnimationController d16b7df8836a4f5694711c32983a4eee:06000400:M [FieldRead]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000DD4:M [FieldWrite]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000E05:M [FieldWrite]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000E47:M [FieldRead]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000E47:M [FieldWrite]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000E4B:M [FieldRead]
//   HeroItemsState d16b7df8836a4f5694711c32983a4eee:06000FB1:M [FieldRead]
//   HeroItemsState d16b7df8836a4f5694711c32983a4eee:06000FB1:M [FieldWrite]
//   GameManager d16b7df8836a4f5694711c32983a4eee:06002469:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldWrite]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldWrite]
//   HeroAnimationController d16b7df8836a4f5694711c32983a4eee:06000400:M [FieldRead]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000DD4:M [FieldWrite]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000E05:M [FieldWrite]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000E47:M [FieldRead]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000E47:M [FieldWrite]
//   HeroController d16b7df8836a4f5694711c32983a4eee:06000E4B:M [FieldRead]
//   HeroItemsState d16b7df8836a4f5694711c32983a4eee:06000FB1:M [FieldRead]
//   HeroItemsState d16b7df8836a4f5694711c32983a4eee:06000FB1:M [FieldWrite]
//   GameManager d16b7df8836a4f5694711c32983a4eee:06002469:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldWrite]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldRead]
//   PlayerData d16b7df8836a4f5694711c32983a4eee:060029B6:M [FieldWrite]
