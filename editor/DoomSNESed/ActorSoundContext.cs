namespace DoomSNESed {
 internal static class ActorSoundContext {
  // Catalog authorizes installed audio. The owned dispatcher count additionally
  // carries structural context through temporary audio-normalized sessions;
  // final exporters must still check against the actual target catalog.
  internal static int Declared(byte[] source){var catalog=AddedSoundCatalog.Find(source);if(catalog!=null)return 107+catalog.Sounds.Length;var helper=ActorSoundCode.Find(source);return helper==null?107:ActorSoundCode.Count(helper.Data,16);}
 }
}
