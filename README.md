# Custom Fee Validator

Starting with DV r84, it is not possible to take jobs if the player has an outstanding debt over $5k. This makes it quite difficult to do jobs back to back, especially when it is not possible to service the current locomotive at the current station.

## Fee Validation Schemes

This mod offers a few fee validation schemes to choose from.
By default only consumables fees are ignored. There is an option to ignore all fees.

### Ignore fees from all locomotives coupled to the last entered locomotive

This fee validation scheme excludes debts for locomotives that are part of the same trainset as the player's most-recently used locomotive.

If the player has debts for damaged cargo or train cars, locomotive repairs, or owes a large amount in emissions taxes, these must still be paid off to accept a new job.

### Ignore fees from all locomotives that have not yet despawned

This fee validation scheme excludes all debts (consumables, repairs, etc.) for all locomotives that still exist in the world. If the player has debts for damaged cargo or train cars, these must still be paid off to accept a new job.


## Building

You'll need Derail Valley with Unity Mod Manager installed.
Symlink `Derail Valley\DerailValley_Data\Managed` folder to `PROJECT_FOLDER\deps\DerailValley\Managed`. There is text file to hint you.
