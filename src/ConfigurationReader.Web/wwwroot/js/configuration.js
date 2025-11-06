// Client-side filtering for configuration table
document.addEventListener('DOMContentLoaded', function() {
    const searchInput = document.getElementById('searchInput');
    
    if (searchInput) {
        searchInput.addEventListener('keyup', function() {
            const filterValue = this.value.toLowerCase();
            const table = document.getElementById('configTable');
            const rows = table.getElementsByTagName('tbody')[0].getElementsByTagName('tr');

            for (let i = 0; i < rows.length; i++) {
                const row = rows[i];
                const applicationName = row.cells[0]?.textContent || '';
                const name = row.cells[1]?.textContent || '';
                const value = row.cells[2]?.textContent || '';

                const searchText = (applicationName + ' ' + name + ' ' + value).toLowerCase();

                if (searchText.indexOf(filterValue) > -1) {
                    row.style.display = '';
                } else {
                    row.style.display = 'none';
                }
            }
        });
    }
});

