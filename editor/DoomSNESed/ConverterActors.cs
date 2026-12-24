using System;using System.IO;
namespace DoomSNESed {
 public sealed class ConverterActorDraft {
  public int Version=1;public string SourceSha256;public ActorProjectDraft Draft;public SpriteProjectDraft Sprites;
  public static ConverterActorDraft Capture(Rom rom,ActorProjectDraft draft=null){var value=new ConverterActorDraft{SourceSha256=rom.SourceHash,Draft=draft??ActorProjectDraft.Import(rom.Bytes)};var directory=SpriteCatalogHooks.FindDirectory(rom.Bytes);if(directory!=null&&directory.Count>232){value.Sprites=SpriteProjectDraft.Capture(rom);value.Version=2;}value.Validate(rom);return Clone(value);}
  public void Validate(Rom rom,AddedSoundProject added=null){if(Version==1&&Sprites==null&&SourceSha256==rom.SourceHash){var directory=SpriteCatalogHooks.FindDirectory(rom.Bytes);if(directory!=null&&directory.Count>232){Sprites=SpriteProjectDraft.Capture(rom);Version=2;}}Bin.Require((Version==1&&Sprites==null||Version==2&&Sprites!=null)&&SourceSha256==rom.SourceHash&&Draft!=null,"Actor edits belong to a different base ROM or use an unsupported format.");if(Sprites!=null){Sprites.Validate();Bin.Require(!RomLayout.SourceBuilt(rom.Bytes),"New sprite directories are not mapped for this relocated DoomFX engine.");}Draft.SpriteCount=Sprites==null?0:Sprites.Count;Draft.Validate(rom.Bytes,SoundChoiceCatalog.For(rom.Bytes,added).Count);}
  public void SetCustomArtwork(GraphicReplacement change){
   Bin.Require(Version==2&&Sprites!=null&&change!=null&&change.Screen==0&&change.Sprite&&change.Id>=232&&change.Id<Sprites.Count,"Choose an existing custom sprite frame.");int index=change.Id-232;var original=Sprites.Frames[index];Sprites.Frames[index]=new SpriteFrameDraft{Name=original.Name,Width=change.Width,Height=change.Height,Pixels=change.Pixels==null?null:(byte[])change.Pixels.Clone()};try{Sprites.Validate();}catch{Sprites.Frames[index]=original;throw;}
  }
  public static ConverterActorDraft Clone(ConverterActorDraft value){if(value==null)return null;var json=ProjectJson.Create();return json.Deserialize<ConverterActorDraft>(json.Serialize(value));}
  public void ApplyTo(Rom rom){Validate(rom,rom.Project.Audio.Added);var copy=Clone(this);rom.Project.CustomSprites=copy.Sprites;rom.Project.ActorDraft=copy.Draft;rom.Project.ActorDraft.ApplySourceMaps(rom.Bytes,rom.Project.Maps,SoundChoiceCatalog.For(rom.Bytes,rom.Project.Audio.Added).Count);}
 }
 public sealed partial class ConverterForm {
  ConverterActorDraft actorChanges;readonly EngineRomCache actorSourceCache=new EngineRomCache();
  ConverterActorDraft ActorsFor(Rom rom){if(actorChanges==null||actorChanges.SourceSha256!=rom.SourceHash)actorChanges=ConverterActorDraft.Capture(rom);return actorChanges;}
  ConverterActorDraft ActorSnapshot(){var rom=actorSourceCache.Get(romPath.Text,resources);var value=ActorsFor(rom);value.Validate(rom,audioChanges.Added);return ConverterActorDraft.Clone(value);}
 }
}
