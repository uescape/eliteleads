document.addEventListener('DOMContentLoaded', function(){
    var mobileToggle = document.getElementById('mobileSidebarToggle');
    if(mobileToggle){
        mobileToggle.addEventListener('click', function(){
            var sidebar = document.querySelector('.app-sidebar-container');
            if(sidebar){ sidebar.classList.toggle('open'); }
        });
    }

    // Simple role modal toggle (mock)
    var profile = document.getElementById('userProfileDropdown');
    if(profile){
        profile.addEventListener('click', function(e){
            // Could open role switch modal
        });
    }
});
