using System;using System.IO;
internal static class CampaignLater {
 public static void Validate(string dir) {
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 10H_F.dll")))!="b1adb3bd7c84498583e8317c5510af94ed8e01f3475782abe8dd7441db886a0b")throw new IOException("Unsupported later campaign script: Dragon 10H_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 11N_F.dll")))!="c67b92645e45d3cf552de13358c24ffc1b782a62f7bce97c312b4b252320fb04")throw new IOException("Unsupported later campaign script: Dragon 11N_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 11O_F.dll")))!="71c147b10f7a1b20c9452e09bef4feaefa3c38bac63064435f67c70098d38a21")throw new IOException("Unsupported later campaign script: Dragon 11O_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 12P_F.dll")))!="abbf2b89f9db60868da772d41e2154d3004536aa59d2fdac9948704a6549d95c")throw new IOException("Unsupported later campaign script: Dragon 12P_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 13R_F.dll")))!="d6ace972ac9f06bd8291ddc3d49d120795a3e9a775ec01531350dce535987682")throw new IOException("Unsupported later campaign script: Dragon 13R_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 4G_F.dll")))!="64e8fe7a56da65b7d02211bb279df0217231d9e1d9b5e7be85860811d800f369")throw new IOException("Unsupported later campaign script: Dragon 4G_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 5D_F.dll")))!="07d666f5360a2dcbc83192e88dbd7712c48faeb676def1b9d175b423fe858018")throw new IOException("Unsupported later campaign script: Dragon 5D_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 5F_F.dll")))!="88cddf7eda3cb0cc375238d7f6e3573942821e2a00da820f7d55228af68f38ab")throw new IOException("Unsupported later campaign script: Dragon 5F_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 6H_F.dll")))!="8d8238f3544bd90e5f6db6bf0294c78e0b022d50bff9b3bad366d8d78785ce85")throw new IOException("Unsupported later campaign script: Dragon 6H_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 7I_F.dll")))!="6163f87c3adb55ce0332975c5291c99a1948d3d495bd9ec69a4dcec32813ddb4")throw new IOException("Unsupported later campaign script: Dragon 7I_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 7J_F.dll")))!="b45bd8f96382399084e949fec4c7e02e6e54df3a9e626cc16b1971b749b69355")throw new IOException("Unsupported later campaign script: Dragon 7J_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 7K_F.dll")))!="f6aa8c4d9401464c46f5fee18a607e141d2c631bdb7e395f7cf074c9ea5175dc")throw new IOException("Unsupported later campaign script: Dragon 7K_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 8L_F.dll")))!="7f3cbd092c9b423aefe5584cc45fa40e80475a21efb450349ef6784bd4f60a40")throw new IOException("Unsupported later campaign script: Dragon 8L_F.dll");
  if(Program.Hash(File.ReadAllBytes(Path.Combine(dir,"Scripts","Dragon 9M_F.dll")))!="59c65babfaf54e98c2dfc82496b0fe66cdc9694d00708839476e663d47a5ea32")throw new IOException("Unsupported later campaign script: Dragon 9M_F.dll");
 }
}
