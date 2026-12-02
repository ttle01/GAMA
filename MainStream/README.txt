L'application nécessite un fichier appsettings.json créer à partir d'un object AppSettings dédié à l'application. Ce fichier doit être conservé
dans External/<Nom de l'app>. Le Sandbox permet de créer ce fichier mais il faut, au préalable ajouter les settings au code.
Se servir de GDCAppSettingsBuilder.cs, ainsi que sont utilisation, comme template pour les autres applications.

Si le fichier appsettings.json existe déjà dans External/<Nom de l'app>, il sera automatiquement checkouté de P4 s'il est checkiné.

Lorsque le sandbox execute, tous les fichers du répertoire External/<Nom de l'app> sont copier dans le répertoire d'exécution donc il est important
de générer appsettings.json avant d'exécuter s'il n'existe pas.

Le Sandbox sauvegarde et recherche les info d'authentification dans un fichier AuthenticationSettings.json à la racine de Output. La première fois, 
les champs seront vide.

Il est possible d'exécuter en débogue le projet GAMA.Client mais
	1- il faut que tout les dll External/<Nom de l'app> soit copier dans le répertoire d'exécution Output/bin/debug, ce que le sandbox fait lors de l'exécution.
	2- il faut que External/<Nom de l'app> contienne un appsettings.json, ce que le sandbox permet de créer.
	3- il faut que les arguments soient ajouter dans les propriétés/debug du projet.
	
Versionnage
-----------
Le versionnage est fait à l'externe à l'aides des outils dans Citools/VisualStudio. En gros, les informations qui sont normalement dans Properties/AssemblyInfo.cs
sont recréer en ajoutant directement dans le fichier du projet:

  <PropertyGroup>
    <VersionXmlFile>..\..\version.xml</VersionXmlFile>
    <CIToolsDir>..\..\CITools</CIToolsDir>
    <ProductName>GAMA</ProductName>
  </PropertyGroup>
  <Import Project="$(CIToolsDir)\VisualStudio\Include.proj" />  

Il faut donc avoir tout le répertoire de CITools et le fichier de version.xml au root de la branche. Il faut retirer tous les attributs d'Assemblies du fichier Properties/AssemblyInfo.cs
et, comme c'est normalement tout ce qu'il contient, il n'est pas nécessaire de le garder. Les units tests peuvent le nécessiter pour accéder au internal.

Pour avoir la Version du dll ou exe dans ajout/suppression de programmes, il faut ajouter le scripts suivant dans le Post Built Event du projet de setup (à modifier selon vos besoin):

	set solutionDir=$(ProjectDir)..\..\
	set projectDir=%solutionDir%GAMA.Toolbar\
	set outputDir=%solutionDir%..\output\bin\Setup\
	set citoolsDir=%solutionDir%..\CITools\
	set scriptDir=%citoolsDir%VisualStudio\

	set scriptFilePath=%scriptDir%UpdateVersionWithBuildNumber.ps1
	set assemblyFilePath=%outputDir%GAMA.Toolbar.exe
	set msiSqlToolFilePath=%citoolsDir%VisualStudio\WiRunSQL.vbs
	set projectTitle=GAMA

	Powershell.exe -noninteractive -executionpolicy remotesigned -File "%scriptFilePath%" -assemblyFilePath "%assemblyFilePath%"  -msiFilePath $(BuiltOuputPath)  -msiSqlToolFilePath "%msiSqlToolFilePath%" -projectTitle "%projectTitle%"

NB: outputDir représente le chemin vers la racine du fichier contenant la version à afficher.