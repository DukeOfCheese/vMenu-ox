RegisterNetEvent('vMenu:Announcement', function(text, seconds)
    lib.notify({
        title = 'Server Announcement',
        description = text,
        icon = 'bullhorn',
        type = 'inform',
        position = 'top',
        duration = seconds * 1000,
    })
    PlaySoundFrontend(-1, 'Event_Message_Purple', 'GTAO_FM_Events_Soundset', true)
end)
