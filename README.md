Patches Find It 2 mod for Cities:Skylines (https://steamcommunity.com/sharedfiles/filedetails/?id=2133885971) to allow for a custom-ordered priority sort, and moving assets between different categories where appropriate. 
For example, relevant props can be moved out of the "Common" category to "Industrial", or all wall-to-wall buildings can be moved to the appropriate W2W category, and so on. 
Recategorization is always live, but priority sort can be disabled/enabled at any time using the toggle patched into the top-right of the Find It panel, or in the Find It Sorter area of the game's options/mod settings panel. 

Assets retain a default priority/categorization unless manually configured in the `FindItSorter.ini` file associated with the mod. 
Thus this mod is mostly beneficial for power users - who have many assets and may want to group relevant assets in the find it panel so they can browse and place assets more easily - rather than relying on heavy use of tagging, search, remembering different keywords, etc. 

To get started, open the mod settings in the game options and press "Edit Config File". This opens `FindItSorter.ini` in the `%LocalAppData%\Colossal Order\Cities_Skylines` directory. 
You can also export all uncategorized assets which will create a `FindItSorter_EXPORT.ini` file in the same location, containing any assets not already listed in `FindItSorter.ini`.

Lines in the ini can either be blank, comments (starting with `#`), predefined categories (starting with `@@`), or assets (one per line). 
Assets are in the format: priority, prefabName. 

Optionally, a category can be appended to the end of an asset (priority, prefabName, category). 
Category names are preset, corresponding to the Find It categories, and are listed in the .ini file.  
It is easier to simply move assets under a category header, however - category headers are prefixed with @@, and any assets listed underneath will be moved to that category until a new category header is parsed, or until the end of file. 

For instance, to move several prop assets into the PropsBillboards category, the ini would look like: 

```
@@PropsBillboards
00010, Prop Name
00010, Prop Name 2
00100, Another Prop
```

Asset names correspond to the internal prefab names (usually in a format like workshopID.prefabName or prefabName.prefabName for local assets) - it's easiest to use the "export uncateegorized assets" option to generate a full list of prefabs and then go through and recategorize during a play session. 
The priority sorting and categorization can be refreshed in real-time using the refresh button now added to the top-right of the Find It panel. 
